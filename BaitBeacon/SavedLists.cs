using System.Text.Json;

namespace BaitBeacon;

public sealed record SavedList(string Key, string Name, string Folder, uint[] ItemIds);

public sealed class SavedLists
{
    private readonly string? root;
    private FileInfo? file;
    private readonly Action read;
    private static readonly EnumerationOptions CompanionSearch = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive, AttributesToSkip = 0, IgnoreInaccessible = false,
    };
    private DateTime lastWrite;
    private long lastLength = -1;
    private bool hasLoaded;
    private readonly FailureCircuit failures;
    public const int MaximumBytes = 8 * 1024 * 1024;
    public bool Stopped => failures.Stopped;
    public Exception? LastError => failures.LastError;
    public long ReadAttempts { get; private set; }
    public string? Error { get; private set; }
    public IReadOnlyList<SavedList> Lists { get; private set; } = [];
    public bool FileExists => file is not null && File.Exists(file.FullName);

    public SavedLists(string ownConfigDirectory, Action<Exception>? onStopped = null, TimeProvider? clock = null)
    {
        root = Directory.GetParent(ownConfigDirectory)?.FullName;
        failures = new FailureCircuit(TimeSpan.FromSeconds(3), onStopped, clock);
        read = ReadIfChanged;
        Reload();
    }

    private void FindPath()
    {
        if (root is null) return;
        // Dalamud stores this companion data in a sibling plugin config directory.
        var directory = Directory.EnumerateDirectories(root, "GatherbuddyReborn", CompanionSearch).FirstOrDefault();
        file = directory is null ? null : new FileInfo(Path.Combine(directory, "auto_gather_lists.json"));
    }

    public bool Reload(bool retry = false)
    {
        if (retry) { failures.Retry(); lastLength = -1; }
        var previous = Lists;
        if (!failures.Run(read) && failures.LastError is not null)
            Error = "read"; // Keep the last valid snapshot while GBR may be rewriting the file.
        return !ReferenceEquals(previous, Lists);
    }

    private void ReadIfChanged()
    {
        // One refresh populates existence, length and timestamp together.
        file?.Refresh();
        if (file is null || !file.Exists && !Directory.Exists(file.DirectoryName)) FindPath();
        if (file is null || !file.Exists)
        {
            if (hasLoaded) throw new FileNotFoundException("The previously loaded list file is missing.");
            Error = "missing";
            return;
        }
        var stamp = file.LastWriteTimeUtc;
        var length = file.Length;
        if (stamp == lastWrite && length == lastLength && Error is null) return;
        ReadAttempts++;
        using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var observedLength = stream.Length;
        if (observedLength > MaximumBytes) throw new IOException("List file exceeds the 8 MiB limit.");
        // Read at most the observed length; a concurrent rewrite is retried, never published partially.
        var bytes = new byte[checked((int)observedLength)];
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1) throw new IOException("List file changed while reading.");
        using var json = JsonDocument.Parse(bytes);
        if (json.RootElement.ValueKind != JsonValueKind.Array) throw new JsonException("Expected an array.");
        var parsed = new List<SavedList>(Math.Min(json.RootElement.GetArrayLength(), 1024));
        var excluded = new HashSet<uint>();
        var ids = new List<uint>();
        foreach (var row in json.RootElement.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty("Name", out var nameValue)
                || nameValue.ValueKind != JsonValueKind.String) throw new JsonException("Invalid list name.");
            var name = nameValue.GetString() ?? string.Empty;
            if (name.Length == 0) throw new JsonException("Empty list name.");
            var folder = row.TryGetProperty("FolderPath", out var folderValue) ? folderValue.GetString() ?? string.Empty : string.Empty;
            // Avoid clearing a very large bucket array for each subsequent tiny list.
            if (excluded.Count > 4096) excluded = new HashSet<uint>();
            else excluded.Clear();
            ids.Clear();
            if (row.TryGetProperty("EnabledItems", out var enabledValue))
            {
                if (enabledValue.ValueKind != JsonValueKind.Object) throw new JsonException("Invalid enabled items.");
                foreach (var item in enabledValue.EnumerateObject())
                {
                    if (!uint.TryParse(item.Name, out var id)
                        || item.Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                        throw new JsonException("Invalid enabled item value.");
                    if (item.Value.ValueKind == JsonValueKind.False) excluded.Add(id);
                }
            }
            if (!row.TryGetProperty("ItemIds", out var items) || items.ValueKind != JsonValueKind.Array)
                throw new JsonException("Invalid item IDs.");
            // Disabled IDs start excluded. Keep only the first occurrence of every other item.
            foreach (var item in items.EnumerateArray())
            {
                var id = item.GetUInt32();
                if (id != 0 && excluded.Add(id)) ids.Add(id);
            }
            parsed.Add(new SavedList(folder + "/" + name, name, folder, ids.ToArray()));
        }
        Lists = parsed;
        lastWrite = stamp;
        lastLength = length;
        hasLoaded = true;
        Error = null;
    }
}
