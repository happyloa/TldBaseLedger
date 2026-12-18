using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TldBaseLedger;

namespace BaseLedger.Tests;

public static class Checks
{
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 8, 0, 0, TimeSpan.Zero);

    public static int Main()
    {
        Model();
        Totals();
        LocalizedLocations();
        ExitAndReload();
        WriterConflict();
        TextEditing();
        Translations();
        Console.WriteLine("Base Ledger checks passed.");
        return 0;
    }

    private static void Totals()
    {
        var ledger = new Ledger();
        var first = Snapshot();
        var second = first with { Region = "Milton", Items = new[]
        {
            new StoredItem("gear_cloth", "布料", "cloth.name", 5),
            new StoredItem("GEAR_Test", "Cloth", null, 1),
            new StoredItem("GEAR_Test", "Cured", "cured.name", 2)
        }};
        ledger.Observe("A", first, true, true);
        ledger.Observe("B", second, true, true);
        static string Localize(string? id, string fallback) => id == "cloth.name" ? "布料" : fallback;
        var index = new LedgerSearch(ledger.Entries, Localize);
        var all = SupplySummary.From(index.Find(""));
        Require(all.Items.Length == 3 && all.Units == 16, "Wrong total or variant count");
        Require(all.Items.Single(i => i.Name == "布料").Units == 13, "Localized stacks were not merged");
        Require(SupplySummary.From(index.Find("Milton 布料")).Units == 5, "Location and item filter");
        Require(SupplySummary.From(index.Find("missing")).Units == 0, "Empty result");
        var unchanged = index.Find("Milton").Single();
        ledger.Observe("A", first with { Items = Array.Empty<StoredItem>() }, false, false);
        index = new LedgerSearch(ledger.Entries, Localize, index);
        Require(ReferenceEquals(unchanged, index.Find("Milton").Single()), "Unchanged entry was reindexed");
        Require(SupplySummary.From(index.Find("")).Units == 8, "Emptied container still counted");
        ledger.Rename("B", "Cabin");
        index = new LedgerSearch(ledger.Entries, Localize, index);
        Require(SupplySummary.From(index.Find("Cabin")).Units == 8, "Rename left stale search terms");
        ledger.Forget("B");
        index = new LedgerSearch(ledger.Entries, Localize, index);
        Require(SupplySummary.From(index.Find("")).Items.Length == 0, "Forgotten container still counted");
        var huge = first with { Items = new[] { first.Items[0] with { Count = int.MaxValue } } };
        ledger.Observe("A", huge, true, true);
        ledger.Observe("B", huge, true, true);
        var total = SupplySummary.From(new LedgerSearch(ledger.Entries, Localize).Find(""));
        Require(total.Units == 2L * int.MaxValue && total.Items.Single().Units == total.Units, "Overflow");
        Console.WriteLine("Totals, filters, cache invalidation, empty containers and large stacks verified.");
    }

    private static void Model()
    {
        var ledger = new Ledger();
        var snapshot = Snapshot();
        Require(!ledger.Observe("office:drawer", snapshot, track: false, opened: true), "Untracked container became visible.");
        Require(ledger.Observe("office:drawer", snapshot, track: true, opened: true), "Container did not get tracked.");
        Require(ledger.Rename("office:drawer", " 樓上的抽屜\t "), "Unicode label was not saved.");
        Require(ledger.Entries.Single().Label == "樓上的抽屜", "Label was not sanitized.");
        Require(!ledger.Observe("office:drawer", snapshot with { SeenAt = Start.AddSeconds(1) }, false, false),
            "Unchanged polling advanced the revision.");
        Require(ledger.Observe("office:drawer", snapshot with { SeenAt = Start.AddDays(1), Day = 10 }, false, true),
            "Reopening did not advance the observation date.");
        Require(ledger.Entries.Single().Label == "樓上的抽屜", "A refresh discarded the label.");
        Require(ledger.Observe("garage:drawer", snapshot with { Region = "Milton", Items = Array.Empty<StoredItem>() }, true, true),
            "An empty container must be trackable.");

        var index = new LedgerSearch(ledger.Entries, (key, fallback) => key == "cloth.name" ? "布料" : fallback);
        Require(index.Find("布料").Single().Items.Single().Item.Count == 8, "Localized item search lost a stack count.");
        Require(index.Find("mystery ＣＬＯＴＨ").Single().Entry.Key == "office:drawer", "Mixed location and normalized item search failed.");
        Require(index.Find("Milton").Single().Items.Length == 0, "Location search omitted an empty container.");
        Require(index.Find("missing").Length == 0, "Nonexistent items matched.");
        Require(index.Find("\uD800").Length == 0, "A partial UTF-16 character should not interrupt search.");
        Require(ledger.Forget("garage:drawer") && !ledger.Forget("garage:drawer"), "Removing a record was not idempotent.");
        Console.WriteLine("Tracking, refreshing, renaming, empty containers, and bilingual search verified.");
    }

    private static void LocalizedLocations()
    {
        InTemporaryDirectory(directory =>
        {
            const string save = "92:sandbox1";
            const string office = "CampOffice:guid:shared";
            const string garage = "Garage:guid:shared";
            var original = new LedgerFile(directory, save);
            original.Ledger.Observe(office, Snapshot() with { Region = "LakeRegion" }, true, true);
            original.Ledger.Rename(office, "樓上的抽屜");
            Require(original.Flush(), "Legacy record could not save.");
            string path = Directory.GetFiles(directory, "*.json").Single();
            string legacyJson = File.ReadAllText(path).Replace(",\"SceneNameId\":null,\"RegionNameId\":null", "");
            File.WriteAllText(path, legacyJson);

            var current = new LedgerFile(directory, save);
            Require(current.State == SaveState.Clean && current.Ledger.Entries.Single().LastSeen.RegionNameId == null,
                "A legacy file without location fields could not load.");
            var observed = Snapshot() with { Region = "LakeRegion", SceneNameId = "office.name", RegionNameId = "lake.name" };
            Require(current.Ledger.Observe(office, observed, false, false), "Location names were not refreshed.");
            Require(current.Ledger.Observe(garage, observed with
            {
                Scene = "Garage", Region = "CoastalRegion", SceneNameId = "garage.name", RegionNameId = "coast.name"
            }, true, true), "The same GUID in another scene collided.");
            Require(current.Flush(), "Localized locations could not save.");
            var reopened = new LedgerFile(directory, save);
            Require(reopened.Ledger.Entries.Count() == 2 && reopened.Ledger.Entries.Single(entry => entry.Key == office).Label == "樓上的抽屜",
                "Cross-scene records or the legacy label were lost.");
            var index = new LedgerSearch(reopened.Ledger.Entries, (id, fallback) => id switch
            {
                "office.name" => "營地辦公室",
                "lake.name" => "神秘湖",
                "garage.name" => "車庫",
                "coast.name" => "沿海公路",
                "cloth.name" => "布料",
                _ => fallback
            });
            var match = index.Find("神秘湖 布料").Single();
            Require(match.Entry.Key == office && match.Location == "神秘湖 / 營地辦公室", "Localized location search mismatched.");
            Require(index.Find("coastalregion 車庫").Single().Entry.Key == garage, "Mixed scene aliases were lost.");
        });
        Console.WriteLine("Localized cross-scene search and compatibility with older snapshots verified.");
    }

    private static void ExitAndReload()
    {
        InTemporaryDirectory(directory =>
        {
            var first = new LedgerFile(directory, "92:sandbox1");
            var second = new LedgerFile(directory, "13:sandbox1");
            first.Ledger.Observe("office:drawer", Snapshot(), true, true);
            Require(first.State == SaveState.Pending && first.Flush(), "First profile did not write.");
            second.Ledger.Observe("garage:drawer", Snapshot(), true, true);
            Require(second.Flush(), "Second profile did not write.");
            var restored = new LedgerFile(directory, "92:sandbox1");
            Require(restored.State == SaveState.Clean && restored.Ledger.Contains("office:drawer") &&
                !restored.Ledger.Contains("garage:drawer"), "Two Survival saves shared data.");
            Require(restored.Ledger.Entries.Single().LastSeen.Items.Single().Count == 8, "Roundtrip lost container counts.");
            restored.Ledger.Observe("office:drawer", Snapshot() with { Items = Array.Empty<StoredItem>() }, false, false);
            Require(restored.Flush(), "An emptied container did not save.");
            Require(new LedgerFile(directory, "92:sandbox1").Ledger.Entries.Single().LastSeen.Items.Length == 0,
                "Old items persisted in an emptied container.");
        });
        Console.WriteLine("Per-save isolation, reload, and emptied container roundtrip verified.");
    }

    private static void WriterConflict()
    {
        InTemporaryDirectory(directory =>
        {
            var first = new LedgerFile(directory, "same-save");
            var stale = new LedgerFile(directory, "same-save");
            first.Ledger.Observe("winner", Snapshot(), true, true);
            stale.Ledger.Observe("stale", Snapshot(), true, true);
            Require(first.Flush() && !stale.Flush() && stale.State == SaveState.ChangedOnDisk, "A stale writer overwrote the ledger.");
            string path = Directory.GetFiles(directory, "*.json").Single();
            var reloaded = new LedgerFile(directory, "same-save");
            Require(reloaded.Ledger.Contains("winner"), "The first writer's data was lost.");
            reloaded.Ledger.Rename("winner", "Spare cloth");
            using (File.Open(path + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Require(!reloaded.Flush() && reloaded.State == SaveState.WriteFailed, "Concurrent lock was ignored.");
            Require(reloaded.Flush(), "A lock failure prevented a later write.");
            File.WriteAllText(path, "{");
            reloaded.Ledger.Rename("winner", "Other name");
            Require(!reloaded.Flush() && File.ReadAllText(path) == "{", "External data was overwritten.");
            var bad = new LedgerFile(directory, "same-save");
            bad.Ledger.Observe("new", Snapshot(), true, true);
            Require(bad.State == SaveState.Unreadable && !bad.Flush() && File.ReadAllText(path) == "{",
                "A malformed profile was overwritten.");
            Require(!Directory.GetFiles(directory, "*.tmp").Any(), "A staged file was left behind.");
        });
        Console.WriteLine("Stale writers, lock retry, damaged files, and atomic cleanup verified.");
    }

    private static void TextEditing()
    {
        var editor = new LedgerTextInput();
        editor.SelectAll("cloth");
        string text = editor.Replace("cloth", "布料\r\nignored", 6);
        Require(text == "布料" && editor.Cursor == 2 && !editor.AllSelected, "Multiline Unicode paste replaced incorrectly.");
        editor.Move(text, right: false);
        text = editor.Replace(text, "🧵", 4);
        Require(text == "布🧵料" && editor.Cursor == 3, "Typing at the caret corrupted the suffix.");
        Require(editor.Delete(text, backward: true) == "布料", "Backspace split a surrogate pair.");
        Require(editor.Replace("布料", "🧵", 3) == "布料", "A short field accepted half of an emoji.");
        editor.MoveTo(1);
        Require(editor.Delete("布🧵料", backward: false) == "布料", "Forward delete split a surrogate pair.");
        editor.SelectAll("布料");
        Require(editor.Delete("布料", backward: false) == "" && editor.Cursor == 0, "Select-all delete failed.");
        Console.WriteLine("Managed text editing, localized paste, caret edits, and Unicode limits verified.");
    }

    private static void Translations()
    {
        var languages = Enum.GetValues<LedgerLanguage>().Where(language => language != LedgerLanguage.Auto).ToArray();
        var keys = Enum.GetValues<TextKey>();
        Require(languages.Length == 19, "Unexpected menu language count.");
        foreach (var language in languages)
        foreach (var key in keys)
        {
            string english = LedgerText.Get(LedgerLanguage.English, key);
            string text = LedgerText.Get(language, key);
            Require(!string.IsNullOrWhiteSpace(text) && Placeholders(english) == Placeholders(text),
                $"Invalid {language} localization for {key}.");
        }
        Console.WriteLine($"{languages.Length} languages and {keys.Length} menu strings verified.");
    }

    private static Observation Snapshot() => new("CampOffice", "Mystery Lake", "Drawer", null, Start, 9,
        new[] { new StoredItem("GEAR_Cloth", "Cloth", "cloth.name", 8) });

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}", RegexOptions.None, TimeSpan.FromSeconds(1))
            .Select(match => match.Value).OrderBy(value => value));

    private static void InTemporaryDirectory(Action<string> check)
    {
        string path = Path.Combine(Path.GetTempPath(), "base-ledger-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try { check(path); }
        finally
        {
            foreach (string file in Directory.EnumerateFiles(path))
                File.Delete(file);
            Directory.Delete(path);
        }
    }

    private static void Require(bool correct, string message)
    {
        if (!correct)
            throw new InvalidOperationException(message);
    }
}
