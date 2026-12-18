using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TldBaseLedger;

internal sealed record StoredItem(string Key, string Name, string? NameId, int Count)
{
    internal static string Identity(string key, string name, string? nameId) =>
        key + "\u001f" + (string.IsNullOrWhiteSpace(nameId) ? name : nameId);
}

internal sealed record Observation(string Scene, string Region, string Name, string? NameId,
    DateTimeOffset SeenAt, int Day, StoredItem[] Items, string? SceneNameId = null, string? RegionNameId = null);

internal sealed record TrackedContainer(string Key, string? Label, Observation LastSeen);

internal sealed class Ledger
{
    internal const int MaximumLabelLength = 72;
    private readonly Dictionary<string, TrackedContainer> entries = new(StringComparer.Ordinal);

    internal Ledger(IEnumerable<TrackedContainer>? initial = null)
    {
        if (initial == null)
            return;
        foreach (TrackedContainer entry in initial)
            entries.Add(entry.Key, entry);
    }

    internal int Revision { get; private set; }
    internal IEnumerable<TrackedContainer> Entries => entries.Values;
    internal bool Contains(string key) => entries.ContainsKey(key);

    internal bool Observe(string key, Observation observation, bool track, bool opened)
    {
        if (!entries.TryGetValue(key, out var previous))
        {
            if (!track)
                return false;
        }
        else if (!opened && SameContents(previous.LastSeen, observation))
        {
            return false;
        }
        entries[key] = new TrackedContainer(key, previous?.Label, observation);
        Revision++;
        return true;
    }

    internal bool Rename(string key, string label)
    {
        if (!entries.TryGetValue(key, out var previous))
            return false;
        string clean = new string(label.Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (clean.Length > MaximumLabelLength)
            clean = clean[..MaximumLabelLength];
        if (clean.Length > 0 && char.IsHighSurrogate(clean[^1]))
            clean = clean[..^1];
        string? replacement = clean.Length == 0 ? null : clean;
        if (previous.Label == replacement)
            return false;
        entries[key] = previous with { Label = replacement };
        Revision++;
        return true;
    }

    internal bool Forget(string key)
    {
        if (!entries.Remove(key))
            return false;
        Revision++;
        return true;
    }

    private static bool SameContents(Observation previous, Observation current) =>
        previous.Scene == current.Scene && previous.Region == current.Region && previous.NameId == current.NameId &&
        previous.SceneNameId == current.SceneNameId && previous.RegionNameId == current.RegionNameId &&
        (previous.NameId != null || previous.Name == current.Name) && previous.Items.AsSpan().SequenceEqual(current.Items);
}

internal sealed record ItemMatch(string Name, StoredItem Item)
{
    internal string Identity { get; } = StoredItem.Identity(Item.Key, Item.Name, Item.NameId);
}
internal sealed record ContainerMatch(string Title, string Location, TrackedContainer Entry, ItemMatch[] Items);

internal readonly record struct SupplyTotal(string Name, string Key, long Units);

internal sealed record SupplySummary(SupplyTotal[] Items, long Units)
{
    internal static SupplySummary From(ContainerMatch[] matches)
    {
        var totals = new Dictionary<string, SupplyTotal>(StringComparer.OrdinalIgnoreCase);
        long units = 0;
        foreach (var container in matches)
        foreach (var match in container.Items)
        {
            var item = match.Item;
            string id = match.Identity;
            totals.TryGetValue(id, out var previous);
            totals[id] = new SupplyTotal(match.Name, item.Key, previous.Units + item.Count);
            units += item.Count;
        }
        return new SupplySummary(totals.Values.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.Key, StringComparer.Ordinal).ToArray(), units);
    }
}

internal sealed class LedgerSearch
{
    private readonly IndexedContainer[] containers;

    internal LedgerSearch(IEnumerable<TrackedContainer> entries, Func<string?, string, string> displayName,
        LedgerSearch? previous = null)
    {
        // Records are replaced on edit. The view discards its index on language or save changes.
        var cached = previous?.containers.ToDictionary(c => c.Entry.Key, StringComparer.Ordinal);
        containers = entries.Select(entry =>
        {
            if (cached != null && cached.TryGetValue(entry.Key, out var old) && ReferenceEquals(old.Entry, entry))
                return old;
            var snapshot = entry.LastSeen;
            string name = displayName(snapshot.NameId, snapshot.Name);
            string title = entry.Label ?? name;
            string scene = displayName(snapshot.SceneNameId, snapshot.Scene);
            string region = displayName(snapshot.RegionNameId, snapshot.Region);
            string location = string.IsNullOrWhiteSpace(region) || region == scene ? scene : $"{region} / {scene}";
            string terms = Normalize($"{title} {name} {region} {scene} {snapshot.Region} {snapshot.Scene}");
            var items = snapshot.Items.Select(item =>
            {
                string localized = displayName(item.NameId, item.Name);
                return new IndexedItem(new ItemMatch(localized, item), Normalize($"{localized} {item.Name} {item.Key}"));
            }).OrderBy(item => item.Match.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
            return new IndexedContainer(title, location, entry, terms, items);
        }).OrderBy(container => container.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(container => container.Entry.Key, StringComparer.Ordinal).ToArray();
    }

    internal ContainerMatch[] Find(string query)
    {
        string[] terms = Normalize(query).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0)
            return containers.Select(container => container.All).ToArray();
        var results = new List<ContainerMatch>();
        foreach (var container in containers)
        {
            string[] remaining = terms.Where(term => !container.Terms.Contains(term, StringComparison.Ordinal)).ToArray();
            if (remaining.Length == 0)
            {
                results.Add(container.All);
                continue;
            }
            var items = container.Items.Where(item => remaining.All(term => item.Terms.Contains(term, StringComparison.Ordinal)))
                .Select(item => item.Match).ToArray();
            if (items.Length > 0)
                results.Add(new ContainerMatch(container.Title, container.Location, container.Entry, items));
        }
        return results.ToArray();
    }

    private static string Normalize(string value)
    {
        try { return value.Normalize(NormalizationForm.FormKC).ToUpperInvariant(); }
        catch (ArgumentException) { return value.ToUpperInvariant(); }
    }

    private sealed record IndexedContainer(string Title, string Location, TrackedContainer Entry, string Terms, IndexedItem[] Items)
    {
        internal ContainerMatch All { get; } = new(Title, Location, Entry, Items.Select(item => item.Match).ToArray());
    }
    private sealed record IndexedItem(ItemMatch Match, string Terms);
}
