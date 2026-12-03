using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TldBaseLedger;

internal enum SaveState { Clean, Pending, Unreadable, ChangedOnDisk, WriteFailed }

internal sealed class LedgerFile
{
    private const int FormatVersion = 1;
    private readonly string path;
    private readonly string saveKey;
    private byte[]? diskVersion;
    private int writtenRevision;

    internal LedgerFile(string directory, string saveKey)
    {
        this.saveKey = saveKey;
        string name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(saveKey)));
        path = Path.Combine(directory, name + ".json");
        try
        {
            diskVersion = ReadBytes();
            if (diskVersion == null)
            {
                Ledger = new Ledger();
                return;
            }
            var document = JsonSerializer.Deserialize<LedgerDocument>(diskVersion);
            if (document == null || document.Version != FormatVersion || document.SaveKey != saveKey || document.Containers == null)
                throw new JsonException("Unrecognized ledger file or save identity.");
            if (document.Containers.Any(entry => !IsValid(entry)) ||
                document.Containers.Select(entry => entry.Key).Distinct(StringComparer.Ordinal).Count() != document.Containers.Length)
                throw new JsonException("Invalid or duplicate container record.");
            Ledger = new Ledger(document.Containers);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            Ledger = new Ledger();
            Issue = SaveState.Unreadable;
            Error = error.Message;
        }
    }

    internal Ledger Ledger { get; }
    internal string? Error { get; private set; }
    private SaveState Issue { get; set; }
    internal SaveState State => Issue != SaveState.Clean ? Issue :
        Ledger.Revision == writtenRevision ? SaveState.Clean : SaveState.Pending;

    internal bool Flush()
    {
        if (Issue is SaveState.Unreadable or SaveState.ChangedOnDisk)
            return false;
        if (Ledger.Revision == writtenRevision)
            return true;

        string directory = Path.GetDirectoryName(path)!;
        string? temporary = null;
        try
        {
            Directory.CreateDirectory(directory);
            using var writerLock = File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            byte[] next = JsonSerializer.SerializeToUtf8Bytes(new LedgerDocument(FormatVersion, saveKey,
                Ledger.Entries.OrderBy(entry => entry.Key, StringComparer.Ordinal).ToArray()));
            temporary = Path.Combine(directory, $".ledger-{Guid.NewGuid():N}.tmp");
            using (var stream = File.Open(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(next);
                stream.Flush(flushToDisk: true);
            }
            byte[]? actual = ReadBytes();
            if (diskVersion == null ? actual != null : actual == null || !diskVersion.AsSpan().SequenceEqual(actual))
            {
                Issue = SaveState.ChangedOnDisk;
                Error = "Ledger changed on disk. Reload the save before writing.";
                return false;
            }
            File.Move(temporary, path, overwrite: diskVersion != null);
            diskVersion = next;
            writtenRevision = Ledger.Revision;
            Issue = SaveState.Clean;
            Error = null;
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Issue = SaveState.WriteFailed;
            Error = error.Message;
            return false;
        }
        finally
        {
            if (temporary != null)
            {
                try { File.Delete(temporary); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    private byte[]? ReadBytes()
    {
        try { return File.ReadAllBytes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    private static bool IsValid(TrackedContainer? entry) => entry != null && !string.IsNullOrWhiteSpace(entry.Key) &&
        entry.LastSeen is { Scene: not null, Region: not null, Name: not null, Items: { } items } &&
        items.All(item => item != null && !string.IsNullOrWhiteSpace(item.Key) && item.Name != null && item.Count > 0);

    private sealed record LedgerDocument(int Version, string SaveKey, TrackedContainer[] Containers);
}
