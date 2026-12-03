using System;
using System.Linq;

namespace TldBaseLedger;

internal sealed class LedgerTextInput
{
    internal int Cursor { get; private set; }
    internal bool AllSelected { get; private set; }

    internal void MoveTo(int index)
    {
        Cursor = index;
        AllSelected = false;
    }

    internal void SelectAll(string value)
    {
        Cursor = value.Length;
        AllSelected = value.Length != 0;
    }

    internal void Move(string value, bool right)
    {
        int current = Math.Min(Cursor, value.Length);
        MoveTo(AllSelected ? (right ? value.Length : 0) : right ? Next(value, current) : Previous(value, current));
    }

    internal string Replace(string value, string input, int limit)
    {
        int end = input.AsSpan().IndexOfAny('\r', '\n');
        if (end >= 0)
            input = input[..end];
        if (input.Any(char.IsControl))
            input = new string(input.Where(character => !char.IsControl(character)).ToArray());
        int cursor = Math.Min(Cursor, value.Length);
        string prefix = AllSelected ? string.Empty : value[..cursor];
        string suffix = AllSelected ? string.Empty : value[cursor..];
        int length = Math.Min(input.Length, Math.Max(0, limit - prefix.Length - suffix.Length));
        if (length > 0 && char.IsHighSurrogate(input[length - 1]))
            length--;
        if (length == 0)
            return value;
        MoveTo(prefix.Length + length);
        return prefix + input[..length] + suffix;
    }

    internal string Delete(string value, bool backward)
    {
        if (AllSelected)
        {
            MoveTo(0);
            return string.Empty;
        }
        int current = Math.Min(Cursor, value.Length);
        int start = backward ? Previous(value, current) : current;
        int end = backward ? current : Next(value, current);
        MoveTo(start);
        return value.Remove(start, end - start);
    }

    private static int Previous(string value, int index) =>
        index == 0 ? 0 : index >= 2 && char.IsSurrogatePair(value, index - 2) ? index - 2 : index - 1;

    private static int Next(string value, int index) =>
        index == value.Length ? index : index + 1 < value.Length && char.IsSurrogatePair(value, index) ? index + 2 : index + 1;
}
