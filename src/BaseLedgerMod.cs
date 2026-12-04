using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Il2Cpp;
using Il2CppInterop.Runtime.Injection;
using MelonLoader;
using MelonLoader.Utils;
using UnityEngine;
using GameInput = Il2Cpp.InputManager;
using UnityObject = UnityEngine.Object;

[assembly: MelonInfo(typeof(TldBaseLedger.BaseLedgerMod), "Base Ledger", "1.0.4", "happyloa")]
[assembly: MelonGame("Hinterland", "TheLongDark")]

namespace TldBaseLedger;

public sealed class BaseLedgerMod : MelonMod
{
    private const float CheckInterval = 0.20f;
    private const float ObservationInterval = 0.75f;
    private readonly LedgerSettings settings = new();
    private readonly LedgerView view = new();
    private readonly Dictionary<string, LedgerFile> unsaved = new(StringComparer.Ordinal);
    private string directory = "";
    private string? activeSave;
    private LedgerFile? file;
    private Container? observed;
    private string? observedKey;
    private bool initialObservation;
    private bool identifiedContainer;
    private PlayerManager? lockedPlayer;
    private GameObject? inputObject;
    private LedgerInputContext? inputContext;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private float nextCheck;
    private float nextObservation;
    private float nextWrite;
    private float toastUntil;
    private TextKey toast;
    private string? toastName;
    private bool open;
    private bool closeRequested;

    public override void OnInitializeMelon()
    {
        directory = Path.Combine(MelonEnvironment.UserDataDirectory, "TldBaseLedger");
        ClassInjector.RegisterTypeInIl2Cpp<LedgerInputContext>();
        settings.AddToModSettings("Base Ledger / 基地物資簿");
        LoggerInstance.Msg("Ready. F8 opens the ledger and F9 tracks the current container (defaults).");
    }

    public override void OnUpdate()
    {
        float now = Time.realtimeSinceStartup;
        try
        {
            if (open && (closeRequested || !Application.isFocused || Input.GetKeyDown(KeyCode.Escape) ||
                (!view.TextFocused && Pressed(settings.OpenKey)) || lockedPlayer == null || lockedPlayer.PlayerIsDead() ||
                GameInput.m_CurrentContext != inputContext || lockedPlayer.GetControlMode() != PlayerControlMode.Locked))
            {
                Close();
                return;
            }

            bool mark = !open && Pressed(settings.TrackKey);
            bool toggle = !open && Pressed(settings.OpenKey);
            if (!mark && !toggle && now < nextCheck)
                return;
            nextCheck = now + CheckInterval;

            bool ready = GameManager.HasPlayerObject() && !GameManager.IsMainMenuActive() &&
                !GameManager.IsStoryMode() && !InterfaceManager.IsPanelLoadingEnabledOrLoading();
            if (!ready)
            {
                Close();
                ClearObservation();
                if (GameManager.IsMainMenuActive())
                    SwitchSave(null);
                return;
            }

            string? saveName = SaveGameSystem.GetCurrentSaveName();
            string? saveKey = SaveGameSystem.m_CurrentGameMode == SaveSlotType.SANDBOX && !string.IsNullOrWhiteSpace(saveName)
                ? $"{SaveGameSystem.m_CurrentGameId.ToString(CultureInfo.InvariantCulture)}:{saveName}" : null;
            SwitchSave(saveKey);
            if (file == null)
            {
                if (mark || toggle)
                    Notify(TextKey.NoSave);
                return;
            }
            if (!open)
                UpdateContainer(mark, now);
            if ((file.State is SaveState.Pending or SaveState.WriteFailed) && now >= nextWrite)
                FlushActive();
            if (toggle && !InterfaceManager.IsOverlayActiveCached() && !uConsole.IsOn())
                Open();
        }
        catch (Exception error)
        {
            nextCheck = now + 2f;
            ClearObservation();
            LoggerInstance.Error(error);
            Close();
        }
    }

    public override void OnLateUpdate()
    {
        if (open && !closeRequested && Application.isFocused)
            MaintainCursor();
    }

    public override void OnGUI()
    {
        if (open && closeRequested)
            return;
        if (!open && toastUntil <= Time.realtimeSinceStartup)
            return;
        try
        {
            if (open && file != null)
                view.Draw(file, settings, () => closeRequested = true, FlushActive);
            else if (toastUntil > Time.realtimeSinceStartup)
                view.DrawToast(settings, toast, toastName);
        }
        catch (Exception error)
        {
            LoggerInstance.Error(error);
            closeRequested = true;
            toastUntil = 0f;
        }
    }

    public override void OnSceneWasInitialized(int buildIndex, string sceneName)
    {
        Close();
        ClearObservation();
        FlushActive();
    }

    public override void OnDeinitializeMelon()
    {
        Close();
        FlushActive();
        foreach (var pending in unsaved.Values)
            pending.Flush();
        if (inputObject != null)
            UnityObject.Destroy(inputObject);
        view.Dispose();
    }

    private static bool Pressed(KeyCode key) => key != KeyCode.None && Application.isFocused && Input.GetKeyDown(key);

    private void SwitchSave(string? key)
    {
        if (activeSave == key)
            return;
        Close();
        ClearObservation();
        if (file != null && activeSave != null && !file.Flush() && file.State == SaveState.WriteFailed)
            unsaved[activeSave] = file;
        activeSave = key;
        file = key == null ? null : unsaved.Remove(key, out var pending) ? pending : new LedgerFile(directory, key);
        nextWrite = 0f;
        toastUntil = 0f;
        view.Reset();
        if (file != null)
        {
            LoggerInstance.Msg($"Opened Survival ledger with {file.Ledger.Entries.Count()} tracked containers.");
            if (file.Error != null)
                LoggerInstance.Warning(file.Error);
        }
    }

    private void UpdateContainer(bool mark, float now)
    {
        Container? current = null;
        if (InterfaceManager.TryGetPanel<Panel_Container>(out var panel) && panel != null &&
            panel.IsEnabled() && panel.m_ContainerMode == Panel_Container.ContainerMode.Standard)
        {
            current = panel.m_Container;
        }
        if (current != observed)
        {
            Observe(false, false);
            ClearObservation();
            observed = current;
        }
        if (current != null && !identifiedContainer && current.IsInspected())
        {
            observedKey = ContainerReader.Identify(current);
            initialObservation = true;
            identifiedContainer = true;
        }
        if (mark)
        {
            if (current == null)
                Notify(TextKey.OpenContainer);
            else if (observedKey == null)
                Notify(TextKey.NoContainerId);
            else if (file!.State is SaveState.Unreadable or SaveState.ChangedOnDisk)
                Notify(file.State == SaveState.Unreadable ? TextKey.Unreadable : TextKey.Conflict);
            else
            {
                Observe(true, true);
                FlushActive();
                if (file.State == SaveState.Clean)
                {
                    LoggerInstance.Msg($"Tracked container in {current.gameObject.scene.name}.");
                    Notify(TextKey.Tracked, file.Ledger.Entries.First(entry => entry.Key == observedKey).LastSeen.Name);
                }
                else
                {
                    Notify(file.State == SaveState.ChangedOnDisk ? TextKey.Conflict : TextKey.WriteFailed);
                }
            }
        }
        else if (observedKey != null && now >= nextObservation)
        {
            nextObservation = now + ObservationInterval;
            Observe(false, initialObservation);
        }
    }

    private void Observe(bool track, bool opened)
    {
        var ledgerFile = file;
        var container = observed;
        var key = observedKey;
        if (ledgerFile is null || key is null || container == null)
            return;
        if (ledgerFile.State is SaveState.Unreadable or SaveState.ChangedOnDisk ||
            (!track && !ledgerFile.Ledger.Contains(key)))
            return;
        var snapshot = ContainerReader.Read(container);
        if (ledgerFile.Ledger.Observe(key, snapshot, track, opened))
            nextWrite = Time.realtimeSinceStartup + 0.4f;
        initialObservation = false;
    }

    private void ClearObservation()
    {
        observed = null;
        observedKey = null;
        initialObservation = false;
        identifiedContainer = false;
        nextObservation = 0f;
    }

    private void FlushActive()
    {
        if (file == null || file.State == SaveState.Clean)
            return;
        SaveState before = file.State;
        if (!file.Flush() && (before == SaveState.Pending || file.State != before))
            LoggerInstance.Warning(file.Error ?? "Could not save the ledger.");
        nextWrite = Time.realtimeSinceStartup + 5f;
    }

    private void Notify(TextKey message, string? name = null)
    {
        toast = message;
        toastName = name;
        toastUntil = Time.realtimeSinceStartup + 5f;
    }

    private void Open()
    {
        var player = GameManager.GetPlayerManagerComponent();
        if (player == null || player.PlayerIsDead() || player.IsActionInProgress ||
            player.GetControlMode() != PlayerControlMode.Normal)
            return;
        if (inputObject == null)
        {
            inputObject = new GameObject("Base Ledger Input");
            UnityObject.DontDestroyOnLoad(inputObject);
            inputContext = inputObject.AddComponent<LedgerInputContext>();
        }
        if (inputContext == null)
            return;

        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        lockedPlayer = player;
        open = true;
        closeRequested = false;
        GameInput.PushContext(inputContext);
        player.SetControlMode(PlayerControlMode.Locked);
        GameInput.ShowCursor(true);
        MaintainCursor();
    }

    private static void MaintainCursor()
    {
        if (Cursor.lockState != CursorLockMode.None)
            Cursor.lockState = CursorLockMode.None;
        // The ledger draws its own pointer because the game's cursor can stay hidden in modal input contexts.
        if (Cursor.visible)
            Cursor.visible = false;
    }

    private void Close()
    {
        if (!open)
            return;
        open = false;
        closeRequested = false;
        try
        {
            try
            {
                if (inputContext != null && GameInput.HasContext(inputContext))
                    GameInput.PopContext(inputContext);
            }
            finally
            {
                try
                {
                    if (lockedPlayer != null && !lockedPlayer.PlayerIsDead() &&
                        lockedPlayer.GetControlMode() == PlayerControlMode.Locked)
                        lockedPlayer.SetControlMode(PlayerControlMode.Normal);
                }
                finally
                {
                    lockedPlayer = null;
                    try { GameInput.ShowCursor(previousCursorVisible); }
                    finally
                    {
                        Cursor.lockState = previousCursorLock;
                        Cursor.visible = previousCursorVisible;
                    }
                }
            }
        }
        catch (Exception error)
        {
            LoggerInstance.Error(error);
        }
        finally
        {
            view.Close();
        }
    }
}

public sealed class LedgerInputContext : MonoBehaviour
{
    public LedgerInputContext(IntPtr pointer) : base(pointer) { }
}
