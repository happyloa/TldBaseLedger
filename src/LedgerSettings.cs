using System;
using ModSettings;
using UnityEngine;

namespace TldBaseLedger;

internal sealed class LedgerSettings : JsonModSettings
{
    private const int Minimum = 70;
    private const int Maximum = 130;

    [Name("Open Base Ledger / 開啟物資簿")]
    [Description("Opens the ledger during Survival gameplay. / 在生存模式中開啟物資簿。")]
    public KeyCode OpenKey = KeyCode.F8;

    [Name("Track open container / 標記目前容器")]
    [Description("Press while an inspected container is open. / 在已搜尋的容器介面中按下。")]
    public KeyCode TrackKey = KeyCode.F9;

    [Name("Menu language / 選單語言")]
    [Choice("Auto / 自動", "繁體中文", "English", "Deutsch", "Русский", "Français", "日本語", "한국어", "简体中文",
        "Svenska", "Türkçe", "Norsk", "Español", "Português (Portugal)", "Português (Brasil)", "Nederlands",
        "Suomi", "Italiano", "Polski", "Українська")]
    public LedgerLanguage Language = LedgerLanguage.Auto;

    [Section("Interface / 介面")]
    [Name("Panel size / 面板大小")]
    [Slider(Minimum, Maximum, NumberFormat = "{0:0}%")]
    public int PanelSize = 100;

    [Name("Text size / 文字大小")]
    [Slider(Minimum, Maximum, NumberFormat = "{0:0}%")]
    public int TextSize = 100;

    internal int Panel => Math.Clamp(PanelSize, Minimum, Maximum);
    internal int Text => Math.Clamp(TextSize, Minimum, Maximum);

    internal void AdjustPanel(int by) => Adjust(ref PanelSize, by);
    internal void AdjustText(int by) => Adjust(ref TextSize, by);

    private void Adjust(ref int field, int by)
    {
        int value = Math.Clamp(Math.Clamp(field, Minimum, Maximum) + by, Minimum, Maximum);
        if (field == value)
            return;
        field = value;
        Save();
        RefreshGUI();
    }
}
