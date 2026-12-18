using System;
using System.Linq;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityObject = UnityEngine.Object;

namespace TldBaseLedger;

internal sealed class LedgerView : IDisposable
{
    private enum EditField { None, Search, Label }

    private const float Width = 1040f;
    private const float Height = 640f;
    private const int LeftRows = 8;
    private static readonly Color Background = new(0.045f, 0.075f, 0.10f);
    private static readonly Color Panel = new(0.067f, 0.11f, 0.14f);
    private static readonly Color Field = new(0.10f, 0.16f, 0.20f);
    private static readonly Color Selected = new(0.16f, 0.30f, 0.34f);
    private static readonly Color Text = new(0.93f, 0.95f, 0.94f);
    private static readonly Color Muted = new(0.64f, 0.74f, 0.78f);
    private static readonly Color Accent = new(0.67f, 0.91f, 0.87f);
    private static readonly Color Warning = new(0.99f, 0.75f, 0.45f);
    private LedgerLanguage language;
    private string? gameLanguage;
    private LedgerLanguage fontLanguage;
    private string? fontGameLanguage;
    private Font? font;
    private GUIStyle? title;
    private GUIStyle body = null!;
    private GUIStyle small = null!;
    private GUIStyle centered = null!;
    private GUIStyle buttonCapture = null!;
    private GUIStyle wrap = null!;
    private GUIStyle toastStyle = null!;
    private readonly LedgerCursor cursor = new();
    private int textScale;
    private LedgerSearch? index;
    private int revision = -1;
    private ContainerMatch[] matches = Array.Empty<ContainerMatch>();
    private SupplySummary? summary;
    private int summaryPage;
    private string query = "";
    private string label = "";
    private string? selected;
    private string? forgetConfirmation;
    private readonly LedgerTextInput textInput = new();
    private EditField focusedField;
    private Rect focusedArea;
    private int containerPage;
    private int itemPage;

    internal bool TextFocused => focusedField != EditField.None;

    internal void Reset()
    {
        index = null;
        revision = -1;
        matches = Array.Empty<ContainerMatch>();
        summary = null;
        query = "";
        label = "";
        selected = null;
        containerPage = 0;
        itemPage = 0;
        Close();
    }

    internal void Close()
    {
        focusedField = EditField.None;
        forgetConfirmation = null;
    }

    public void Dispose()
    {
        if (font != null)
            UnityObject.Destroy(font);
        font = null;
        cursor.Dispose();
    }

    internal void Draw(LedgerFile file, LedgerSettings settings, Action close, Action flush)
    {
        Prepare(settings);
        if (revision != file.Ledger.Revision || index == null)
        {
            index = new LedgerSearch(file.Ledger.Entries, DisplayName, index);
            revision = file.Ledger.Revision;
            Find();
        }
        float scale = Math.Min(1.18f * (Screen.height / 1080f) * settings.Panel / 100f,
            Math.Min((Screen.width - 24f) / Width, (Screen.height - 24f) / Height));
        if (scale <= 0)
            return;

        Matrix4x4 matrix = GUI.matrix;
        int depth = GUI.depth;
        Color color = GUI.color;
        bool enabled = GUI.enabled;
        try
        {
            GUI.depth = -1000;
            GUI.color = Color.white;
            Paint(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, .45f));
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - Width * scale) / 2f, (Screen.height - Height * scale) / 2f, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));
            var current = Event.current;
            if (TextFocused && current.type == EventType.MouseDown && current.button == 0 && !focusedArea.Contains(current.mousePosition))
                focusedField = EditField.None;
            Paint(new Rect(0, 0, Width, Height), Background);
            Paint(new Rect(0, 0, Width, 3), Accent);
            Label(new Rect(24, 13, 670, 41), T(TextKey.Title), title!, Text);
            Label(new Rect(25, 55, 950, 23), Format(TextKey.Help, Shortcut(settings.TrackKey)), small, Muted);
            if (Button(new Rect(974, 18, 42, 39), "×"))
                close();

            string editedQuery = TextField(new Rect(24, 88, 652, 42), EditField.Search, query, T(TextKey.Search), 140);
            if (Button(new Rect(684, 88, 112, 42), T(TextKey.Clear)))
                editedQuery = "";
            if (query != editedQuery)
            {
                query = editedQuery;
                containerPage = 0;
                itemPage = 0;
                Find();
            }

            if (Button(new Rect(804, 88, 212, 42), T(summary == null ? TextKey.Totals : TextKey.Details)))
            {
                summary = summary == null ? SupplySummary.From(matches) : null;
                summaryPage = 0;
                forgetConfirmation = null;
            }

            Paint(new Rect(24, 143, 365, 431), Panel);
            Paint(new Rect(402, 143, 614, 431), Panel);
            DrawContainers();
            if (summary is { } totals)
                DrawTotals(totals);
            else
                DrawDetails(file, settings.Text, flush);
            DrawFooter(file.State, settings);
            GUI.matrix = Matrix4x4.identity;
            cursor.Draw();
        }
        finally
        {
            GUI.matrix = matrix;
            GUI.color = color;
            GUI.depth = depth;
            GUI.enabled = enabled;
        }
    }

    internal void DrawToast(LedgerSettings settings, TextKey message, string? name)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Prepare(settings);
        int depth = GUI.depth;
        Color color = GUI.color;
        Matrix4x4 matrix = GUI.matrix;
        try
        {
            GUI.depth = -1000;
            GUI.color = Color.white;
            GUI.matrix = Matrix4x4.identity;
            float scale = Math.Clamp(Screen.height / 1080f, .65f, 2.5f);
            float width = Math.Min(Screen.width - 28f, 680f * scale);
            if (width <= 0)
                return;
            var rect = new Rect((Screen.width - width) / 2f, Screen.height * 0.065f, width, 80f * scale);
            bool tracked = message == TextKey.Tracked;
            Color accent = tracked ? Accent : Warning;
            Paint(new Rect(rect.x, rect.y + 4f * scale, rect.width, rect.height), new Color(0, 0, 0, .55f));
            Paint(rect, Background);
            Paint(new Rect(rect.x, rect.y, 6f * scale, rect.height), accent);
            int fontSize = Mathf.RoundToInt(23f * scale * settings.Text / 100f);
            if (toastStyle.fontSize != fontSize)
                toastStyle.fontSize = fontSize;
            float inset = 22f * scale;
            Label(new Rect(rect.x + inset, rect.y, rect.width - 2f * inset, rect.height),
                tracked ? Format(message, name ?? "") : T(message), toastStyle, accent);
        }
        finally
        {
            GUI.matrix = matrix;
            GUI.depth = depth;
            GUI.color = color;
        }
    }

    private void DrawContainers()
    {
        Label(new Rect(38, 150, 339, 32), Format(TextKey.Containers, matches.Length), body, Accent);
        if (matches.Length == 0)
        {
            Label(new Rect(38, 185, 334, 116), T(query.Length == 0 ? TextKey.Empty : TextKey.NoResults), wrap, Muted);
            return;
        }

        containerPage = Page(new Rect(36, 526, 340, 33), new Rect(32, 182, 350, 342),
            containerPage, PageCount(matches.Length, LeftRows));
        int first = containerPage * LeftRows;
        for (int offset = 0; offset < LeftRows && first + offset < matches.Length; offset++)
        {
            var match = matches[first + offset];
            var area = new Rect(36, 184 + offset * 42, 340, 38);
            if (Click(area, summary == null && match.Entry.Key == selected))
            {
                summary = null;
                Select(match);
            }
            Label(new Rect(area.x + 8, area.y, 278, 21), match.Title, body, Text);
            Label(new Rect(area.x + 8, area.y + 20, 316, 16), match.Location, small, Muted);
            Label(new Rect(area.x + 286, area.y, 51, 21), match.Items.Length.ToString(), centered, Accent);
        }
    }

    private void DrawTotals(SupplySummary totals)
    {
        Label(new Rect(420, 149, 578, 34), string.Format(T(TextKey.Counts), totals.Items.Length, totals.Units), body, Accent);
        Label(new Rect(420, 183, 578, 42), T(TextKey.Scope), wrap, Muted);
        if (totals.Items.Length == 0)
        {
            Label(new Rect(420, 238, 578, 60), T(matches.Length == 0 ? TextKey.NoResults : TextKey.NoItems), wrap, Muted);
            return;
        }

        const int rows = 6;
        summaryPage = Page(new Rect(420, 526, 580, 33), new Rect(415, 226, 590, 294),
            summaryPage, PageCount(totals.Items.Length, rows));
        int first = summaryPage * rows;
        for (int offset = 0; offset < rows && first + offset < totals.Items.Length; offset++)
        {
            var item = totals.Items[first + offset];
            float y = 226 + offset * 49;
            if (offset % 2 == 0)
                Paint(new Rect(419, y, 581, 47), Field);
            Label(new Rect(429, y, 417, 25), item.Name, body, Text);
            Label(new Rect(429, y + 24, 417, 21), item.Key, small, Muted);
            Label(new Rect(850, y, 144, 47), $"×{item.Units}", centered, Accent);
        }
    }

    private void DrawDetails(LedgerFile file, int size, Action flush)
    {
        var match = matches.FirstOrDefault(item => item.Entry.Key == selected);
        if (match == null)
        {
            Label(new Rect(420, 165, 570, 44), T(TextKey.Select), wrap, Muted);
            return;
        }
        var snapshot = match.Entry.LastSeen;
        Label(new Rect(420, 151, 574, 34), match.Title, body, Text);
        Label(new Rect(420, 184, 574, 22), match.Location, small, Muted);
        string time = snapshot.SeenAt.ToLocalTime().ToString("g");
        if (snapshot.Day > 0)
            time = Format(TextKey.Day, snapshot.Day) + " · " + time;
        Label(new Rect(420, 206, 574, 22), Format(TextKey.Seen, time), small, Muted);

        bool enabled = GUI.enabled;
        try
        {
            GUI.enabled = enabled && file.State is not (SaveState.Unreadable or SaveState.ChangedOnDisk);
            label = TextField(new Rect(420, 235, 422, 33), EditField.Label, label, T(TextKey.Label), Ledger.MaximumLabelLength);
            if (Button(new Rect(848, 235, 152, 33), T(TextKey.SaveLabel)) && file.Ledger.Rename(match.Entry.Key, label))
            {
                forgetConfirmation = null;
                flush();
            }
        }
        finally { GUI.enabled = enabled; }

        if (match.Items.Length == 0)
            Label(new Rect(421, 282, 574, 43), T(TextKey.NoItems), wrap, Muted);
        int rows = size > 115 ? 7 : 8;
        itemPage = Page(new Rect(420, 526, 328, 33), new Rect(415, 278, 590, 242), itemPage, PageCount(match.Items.Length, rows));
        int first = itemPage * rows;
        float height = 232f / rows;
        for (int offset = 0; offset < rows && first + offset < match.Items.Length; offset++)
        {
            var item = match.Items[first + offset];
            float y = 281 + offset * height;
            if (offset % 2 == 0)
                Paint(new Rect(419, y, 581, height - 2), Field);
            Label(new Rect(429, y, 498, height - 2), item.Name, body, Text);
            Label(new Rect(932, y, 62, height - 2), $"×{item.Item.Count}", centered, Accent);
        }

        try
        {
            GUI.enabled = enabled && file.State is not (SaveState.Unreadable or SaveState.ChangedOnDisk);
            if (Button(new Rect(756, 526, 244, 33), T(forgetConfirmation == selected ? TextKey.Confirm : TextKey.Forget)))
            {
                if (forgetConfirmation == selected)
                {
                    file.Ledger.Forget(match.Entry.Key);
                    selected = null;
                    forgetConfirmation = null;
                    flush();
                }
                else
                {
                    forgetConfirmation = selected;
                }
            }
        }
        finally { GUI.enabled = enabled; }
    }

    private void DrawFooter(SaveState state, LedgerSettings settings)
    {
        var message = state switch
        {
            SaveState.Unreadable => TextKey.Unreadable,
            SaveState.ChangedOnDisk => TextKey.Conflict,
            SaveState.WriteFailed => TextKey.WriteFailed,
            _ => (TextKey?)null
        };
        if (message is { } key)
            Label(new Rect(24, 589, 627, 37), T(key), wrap, Warning);
        ScaleButtons(664, T(TextKey.Panel), settings.Panel, settings.AdjustPanel);
        ScaleButtons(842, T(TextKey.Text), settings.Text, settings.AdjustText);
    }

    private void ScaleButtons(float x, string titleText, int value, Action<int> adjust)
    {
        Label(new Rect(x, 579, 166, 24), titleText, centered, Muted);
        if (Button(new Rect(x, 604, 42, 27), "−"))
            adjust(-5);
        Label(new Rect(x + 44, 604, 78, 27), $"{value}%", centered, Text);
        if (Button(new Rect(x + 124, 604, 42, 27), "+"))
            adjust(5);
    }

    private int Page(Rect bar, Rect zone, int indexValue, int count)
    {
        int page = Math.Clamp(indexValue, 0, count - 1);
        if (count <= 1)
            return page;
        var current = Event.current;
        if (current.type == EventType.ScrollWheel && zone.Contains(current.mousePosition))
        {
            page = Math.Clamp(page + Math.Sign(current.delta.y), 0, count - 1);
            current.Use();
        }
        if (Button(new Rect(bar.x, bar.y, 84, bar.height), "‹"))
            page = Math.Max(0, page - 1);
        if (Button(new Rect(bar.xMax - 84, bar.y, 84, bar.height), "›"))
            page = Math.Min(count - 1, page + 1);
        Label(new Rect(bar.x + 94, bar.y, bar.width - 188, bar.height), $"{page + 1} / {count}", centered, Muted);
        return page;
    }

    private void Find()
    {
        matches = index!.Find(query);
        if (summary != null)
        {
            summary = SupplySummary.From(matches);
            summaryPage = 0;
        }
        if (selected != null && matches.Any(match => match.Entry.Key == selected))
            return;
        if (matches.Length > 0)
            Select(matches[0]);
        else
            selected = null;
    }

    private void Select(ContainerMatch match)
    {
        if (selected == match.Entry.Key)
            return;
        selected = match.Entry.Key;
        label = match.Entry.Label ?? "";
        if (focusedField == EditField.Label)
            focusedField = EditField.None;
        itemPage = 0;
        forgetConfirmation = null;
    }

    private void Prepare(LedgerSettings settings)
    {
        string game = Localization.Language ?? "";
        if (game != gameLanguage)
        {
            gameLanguage = game;
            index = null;
        }
        language = settings.Language == LedgerLanguage.Auto ? LedgerText.FromGame(game) : settings.Language;
        if (title == null || fontLanguage != language || fontGameLanguage != game)
        {
            if (font != null)
                UnityObject.Destroy(font);
            var faces = new[] { FontName(language), FontName(LedgerText.FromGame(game)), "Segoe UI", "Microsoft JhengHei",
                "Microsoft YaHei", "Yu Gothic", "Malgun Gothic", "Noto Sans CJK SC", "Arial" }.Distinct().ToArray();
            font = Font.CreateDynamicFontFromOSFont(new Il2CppStringArray(faces), 16);
            fontLanguage = language;
            fontGameLanguage = game;
            title = Style(TextAnchor.MiddleLeft, FontStyle.Bold);
            body = Style(TextAnchor.MiddleLeft);
            small = Style(TextAnchor.MiddleLeft);
            centered = Style(TextAnchor.MiddleCenter);
            wrap = Style(TextAnchor.MiddleLeft);
            wrap.wordWrap = true;
            toastStyle = Style(TextAnchor.MiddleLeft, FontStyle.Bold);
            toastStyle.wordWrap = true;
            buttonCapture = new GUIStyle();
            textScale = 0;
        }
        if (textScale != settings.Text)
        {
            textScale = settings.Text;
            float factor = textScale / 100f;
            title.fontSize = Mathf.RoundToInt(29f * factor);
            body.fontSize = centered.fontSize = Mathf.RoundToInt(15f * factor);
            small.fontSize = wrap.fontSize = Mathf.RoundToInt(13f * factor);
        }
    }

    private GUIStyle Style(TextAnchor anchor, FontStyle weight = FontStyle.Normal)
    {
        var style = new GUIStyle { font = font, fontStyle = weight, alignment = anchor, clipping = TextClipping.Clip };
        style.normal.textColor = Text;
        style.hover.textColor = Text;
        style.active.textColor = Text;
        style.focused.textColor = Text;
        return style;
    }

    // TLD's generated IL2CPP assemblies omit methods used by Unity's native text editor.
    private string TextField(Rect area, EditField field, string value, string placeholder, int limit)
    {
        var current = Event.current;
        if (GUI.enabled && current.type == EventType.MouseDown && current.button == 0 && area.Contains(current.mousePosition))
        {
            focusedField = field;
            textInput.MoveTo(value.Length);
            current.Use();
        }

        bool focused = GUI.enabled && focusedField == field;
        if (focused)
        {
            focusedArea = area;
            if (current.type == EventType.KeyDown && current.keyCode != KeyCode.Escape)
            {
                value = Edit(value, limit, current);
                focused = focusedField == field;
                current.Use();
            }
        }
        Paint(area, focused ? Selected : Field);
        var textArea = new Rect(area.x + 10, area.y, area.width - 20, area.height);
        if (value.Length == 0 && !focused)
            Label(textArea, placeholder, small, Muted);
        else
        {
            bool selection = focused && textInput.AllSelected;
            string displayed = focused && !selection ? value.Insert(Math.Min(textInput.Cursor, value.Length), "|") : value;
            Label(textArea, displayed, body, selection ? Accent : Text);
        }
        return value;
    }

    private string Edit(string value, int limit, Event current)
    {
        if (current.control || current.command)
        {
            if (current.keyCode == KeyCode.A)
                textInput.SelectAll(value);
            if (current.keyCode == KeyCode.V)
                return textInput.Replace(value, GUIUtility.systemCopyBuffer ?? "", limit);
            return value;
        }

        switch (current.keyCode)
        {
            case KeyCode.Backspace:
            case KeyCode.Delete:
                return textInput.Delete(value, current.keyCode == KeyCode.Backspace);
            case KeyCode.LeftArrow:
            case KeyCode.RightArrow:
                textInput.Move(value, current.keyCode == KeyCode.RightArrow);
                break;
            case KeyCode.Home:
            case KeyCode.End:
                textInput.MoveTo(current.keyCode == KeyCode.Home ? 0 : value.Length);
                break;
            case KeyCode.Return:
            case KeyCode.KeypadEnter:
            case KeyCode.Tab:
                focusedField = EditField.None;
                break;
            default:
                if (!current.alt && !char.IsControl(current.character) && !char.IsSurrogate(current.character))
                    return textInput.Replace(value, current.character.ToString(), limit);
                break;
        }
        return value;
    }

    private bool Button(Rect area, string text)
    {
        bool clicked = Click(area, false);
        Label(area, text, centered, GUI.enabled ? Text : Muted);
        return clicked;
    }

    private bool Click(Rect area, bool chosen)
    {
        Paint(area, GUI.enabled && (chosen || area.Contains(Event.current.mousePosition)) ? Selected : Field);
        return GUI.Button(area, "", buttonCapture);
    }

    private static void Paint(Rect area, Color color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Color previous = GUI.color;
        try
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
        }
        finally { GUI.color = previous; }
    }

    private static void Label(Rect area, string text, GUIStyle style, Color color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        style.normal.textColor = color;
        GUI.Label(area, text, style);
    }

    private static string DisplayName(string? id, string fallback)
    {
        if (id == null)
            return fallback;
        string? localized = Localization.Get(id);
        return string.IsNullOrWhiteSpace(localized) || localized == id ? fallback : localized;
    }

    private static int PageCount(int count, int size) => Math.Max(1, (count + size - 1) / size);
    private static string Shortcut(KeyCode key) => key == KeyCode.None ? "—" : key.ToString();
    private string T(TextKey key) => LedgerText.Get(language, key);
    private string Format(TextKey key, object value) => string.Format(T(key), value);

    private static string FontName(LedgerLanguage language) => language switch
    {
        LedgerLanguage.TraditionalChinese => "Microsoft JhengHei",
        LedgerLanguage.SimplifiedChinese => "Microsoft YaHei",
        LedgerLanguage.Japanese => "Yu Gothic",
        LedgerLanguage.Korean => "Malgun Gothic",
        _ => "Segoe UI"
    };
}
