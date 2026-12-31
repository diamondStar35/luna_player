using System.Collections;
using LunaPlayer.Configuration;
namespace LunaPlayer.Playlist;

internal sealed class SourceCollection : IReadOnlyList<PlaylistItem>
{
    private readonly List<PlaylistItem> _items = [];
    private List<SavedEntry>? _saved;
    // These describe source occurrences, so only source edits invalidate them, not navigation.
    private PlaylistItem[]? _snapshot;
    private string[]? _files;
    private string? _identity;
    private HashSet<string>? _pathKeys;
    public int Count => _items.Count;
    public PlaylistItem this[int index] => _items[index];
    internal IReadOnlyList<SavedEntry>? SavedSnapshot => _saved?.ToArray();
    internal IReadOnlyList<PlaylistItem> Snapshot() => _snapshot ??= _items.ToArray();
    internal string Identity => _identity ??= string.Join(";", _items.Select(item => item.Id));
    internal IReadOnlyList<string> Files => _files ??= _items.Select(item => item.Path)
        .DistinctBy(Paths.Key, StringComparer.OrdinalIgnoreCase).ToArray();
    internal bool ContainsPath(string path) => (_pathKeys ??= _items.Select(item => Paths.Key(item.Path))
        .ToHashSet(StringComparer.OrdinalIgnoreCase)).Contains(Paths.Key(path));
    private void Invalidate() { _snapshot = null; _files = null; _identity = null; _pathKeys = null; }
    internal void ReplaceSaved(IEnumerable<SavedEntry>? entries) => _saved = entries?.ToList();
    internal void Add(PlaylistItem item)
    {
        _items.Add(item);
        Invalidate();
        _saved?.Add(SavedEntry.FromPath(item.Path));
    }
    internal void AddRange(IEnumerable<PlaylistItem> items) { foreach (var item in items) Add(item); }
    internal void Insert(IEnumerable<PlaylistItem> items, Guid? after)
    {
        var index = after.HasValue ? _items.FindLastIndex(x => x.SourceId == after.Value) + 1 : _items.Count;
        _items.InsertRange(index, items);
        Invalidate();
    }
    internal void Replace(IEnumerable<PlaylistItem> items) { _items.Clear(); _items.AddRange(items); Invalidate(); }
    internal void Clear() { _items.Clear(); Invalidate(); }
    internal void RemoveAll(Predicate<PlaylistItem> match) { if (_items.RemoveAll(match) > 0) Invalidate(); }
    internal void Rename(string oldPath, string newPath)
    {
        for (var i = 0; i < _items.Count; i++)
            if (Paths.AreSame(_items[i].Path, oldPath)) _items[i] = _items[i] with { Path = newPath };
        Invalidate();
    }
    internal void ForgetSaved(string path)
        => _saved?.RemoveAll(entry => entry.Kind != EntryKind.Folder && Paths.AreSame(entry.Location, path));
    internal void RenameSaved(string oldPath, string newPath)
    {
        if (_saved is null) return;
        for (var i = 0; i < _saved.Count; i++)
            if (Paths.AreSame(_saved[i].Location, oldPath)) _saved[i] = _saved[i] with { Location = newPath };
    }
    public IEnumerator<PlaylistItem> GetEnumerator() => _items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
