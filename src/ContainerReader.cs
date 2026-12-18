using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Il2Cpp;

namespace TldBaseLedger;

internal static class ContainerReader
{
    private static Il2CppSystem.Collections.Generic.List<GearItem>? gearBuffer;

    internal static string? Identify(Container container)
    {
        var obj = container.gameObject;
        string scene = obj.scene.name;
        if (string.IsNullOrWhiteSpace(scene) || container.GetComponentInParent<GearItem>() != null)
            return null;
        string guid = ObjectGuid.MaybeGetGuidFromGameObject(obj);
        if (!string.IsNullOrWhiteSpace(guid))
            return $"{scene}:guid:{guid}";
        if (container.GetComponentInParent<DecorationItem>() != null)
            return null;

        // Some fixed scene props have no ObjectGuid. Their named scene hierarchy and position identify them on reload.
        var path = new Stack<string>();
        for (var part = container.transform; part != null; part = part.parent)
        {
            if (part.name.Contains("(Clone)", StringComparison.Ordinal))
                return null;
            path.Push(part.name.Replace("/", "%2F", StringComparison.Ordinal));
        }
        var position = container.transform.position;
        return string.Create(CultureInfo.InvariantCulture,
            $"{scene}:fixed:{string.Join("/", path)}:{position.x:F2},{position.y:F2},{position.z:F2}");
    }

    // Container reads run synchronously on the game thread. Only the snapshot array escapes.
    private static readonly Dictionary<string, StoredItem> ItemBuffer = new(StringComparer.OrdinalIgnoreCase);

    internal static Observation Read(Container container)
    {
        try { return ReadSnapshot(container, ItemBuffer); }
        finally { ItemBuffer.Clear(); }
    }

    private static Observation ReadSnapshot(Container container, Dictionary<string, StoredItem> items)
    {
        var gear = gearBuffer ??= new Il2CppSystem.Collections.Generic.List<GearItem>();
        try
        {
            container.GetItems(gear);
            for (int index = 0; index < gear.Count; index++)
            {
                var item = gear[index];
                if (item == null)
                    continue;
                string? id = item.m_DisplayNameOverrideLocID;
                if (string.IsNullOrEmpty(id))
                    id = item.GearItemData?.DisplayNameLocID;
                Add(items, item.name, item.GetBasicDisplayNameForInventoryInterfaces(), id, item.GetStackableItem());
            }
        }
        finally { gear.Clear(); }

        var decorations = container.m_DecorationItems;
        if (decorations != null)
        {
            for (int index = 0; index < decorations.Count; index++)
            {
                var item = decorations[index];
                if (item != null)
                    Add(items, item.name, item.DisplayName, item.DisplayNameLocId, item.GetStackableItem());
            }
        }

        string scene = container.gameObject.scene.name;
        string region = GameManager.TryGetCurrentRegionName() ?? "";
        var label = container.LocalizedDisplayName;
        string name = label?.Text() ?? "";
        string? nameId = label?.m_LocalizationID;
        var clock = GameManager.GetTimeOfDayComponent();
        var sceneSet = GameManager.m_ActiveSceneSet;
        string? sceneNameId = sceneSet == null ? null : sceneSet.NameLocId;
        string? regionNameId = sceneSet == null ? null : sceneSet.RegionGroupNameLocId;
        var sorted = items.Values.ToArray();
        Array.Sort(sorted, CompareItems);
        return new Observation(scene, region, string.IsNullOrWhiteSpace(name) ? WithoutClone(container.name) : name,
            string.IsNullOrEmpty(nameId) ? null : nameId, DateTimeOffset.UtcNow, clock == null ? 0 : clock.GetDayNumber(),
            sorted,
            string.IsNullOrWhiteSpace(sceneNameId) ? null : sceneNameId,
            string.IsNullOrWhiteSpace(regionNameId) ? null : regionNameId);
    }

    private static int CompareItems(StoredItem left, StoredItem right)
    {
        int key = StringComparer.OrdinalIgnoreCase.Compare(left.Key, right.Key);
        if (key != 0)
            return key;
        int id = StringComparer.Ordinal.Compare(left.NameId, right.NameId);
        return id != 0 ? id : StringComparer.Ordinal.Compare(left.Name, right.Name);
    }

    private static void Add(Dictionary<string, StoredItem> items, string objectName, string displayName, string? nameId, StackableItem? stack)
    {
        string key = WithoutClone(objectName);
        int count = stack == null ? 1 : stack.m_Units;
        if (count <= 0 || string.IsNullOrWhiteSpace(key))
            return;
        string name = string.IsNullOrWhiteSpace(displayName) ? key : displayName;
        string identifier = StoredItem.Identity(key, name, nameId);
        if (items.TryGetValue(identifier, out var previous))
            count = (int)Math.Min((long)previous.Count + count, int.MaxValue);
        items[identifier] = new StoredItem(key, name, string.IsNullOrWhiteSpace(nameId) ? null : nameId, count);
    }

    private static string WithoutClone(string name)
    {
        int suffix = name.IndexOf("(Clone)", StringComparison.Ordinal);
        return (suffix < 0 ? name : name[..suffix]).Trim();
    }
}
