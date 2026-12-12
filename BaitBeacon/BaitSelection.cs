using System.Globalization;

namespace BaitBeacon;

// Only the active selection is retained. A rewrite of another list doesn't change its bait.
internal sealed class BaitSelection(BaitCatalog catalog, Func<uint, bool> isRodFish, Func<uint, bool> isBait)
{
    public SavedList? Selected { get; private set; }
    public BaitResult Result { get; private set; } = new(new HashSet<uint>(), new HashSet<uint>());

    public void Select(IReadOnlyList<SavedList> lists, string key)
    {
        SavedList? next = null;
        for (var i = 0; i < lists.Count; i++)
        {
            if (lists[i].Key != key) continue;
            next = lists[i];
            break;
        }
        var previous = Selected;
        Selected = next;
        if (ReferenceEquals(previous, next) ||
            (previous != null && next != null && previous.ItemIds.AsSpan().SequenceEqual(next.ItemIds))) return;

        Result = next == null
            ? new BaitResult(new HashSet<uint>(), new HashSet<uint>())
            : catalog.Resolve(next.ItemIds.Where(isRodFish), isBait);
    }
}

// Item names are stable within a language. Quantities can change on every draw.
internal sealed class BaitRows(Func<uint, string> itemName)
{
    private BaitResult? source;
    private string? language;
    private CultureInfo? culture;
    public Row[] Bait { get; private set; } = [];
    public string[] Unknown { get; private set; } = [];

    public void Prepare(BaitResult result, string? code)
    {
        if (ReferenceEquals(source, result) && language == code && culture == CultureInfo.CurrentCulture) return;
        Rebuild(result, code);
    }

    private void Rebuild(BaitResult result, string? code)
    {
        var format = Loc.Get(code, "Count");
        Bait = result.BaitIds.Select(id => new Row(id, itemName(id), format)).OrderBy(x => x.Name).ToArray();
        Unknown = result.UnknownFishIds.Select(itemName).Order().ToArray();
        source = result;
        language = code;
        culture = CultureInfo.CurrentCulture;
    }

    internal sealed class Row(uint id, string name, string format)
    {
        public uint Id { get; } = id;
        public string Name { get; } = name;
        private int lastCount;
        private string? line;

        public string Line(int count)
        {
            if (line != null && count == lastCount) return line;
            line = $"{Name}  |  {string.Format(format, count)}";
            lastCount = count;
            return line;
        }
    }
}
