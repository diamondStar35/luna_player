using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;

namespace LunaPlayer.Playlist;

internal sealed class MarkedFileSet
{
    private readonly HashSet<string> _keys = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<string>? _countFiles;
    private int _count;

    internal bool? Toggle(string? path)
    {
        if (path is null) return null;
        _countFiles = null;
        var key = Paths.Key(path);
        if (_keys.Remove(key)) return false;
        _keys.Add(key);
        return true;
    }

    internal bool ToggleAll(IReadOnlyList<string> files)
    {
        var mark = !AreAll(files);
        _countFiles = null;
        _keys.Clear();
        if (mark) foreach (var path in files) _keys.Add(Paths.Key(path));
        return mark;
    }

    internal bool Clear()
    {
        var changed = _keys.Count > 0;
        _countFiles = null;
        _keys.Clear();
        return changed;
    }

    internal void Replace(string oldPath, string newPath)
    { if (_keys.Remove(Paths.Key(oldPath))) { _keys.Add(Paths.Key(newPath)); _countFiles = null; } }
    internal void Remove(IEnumerable<string> paths) { foreach (var path in paths) if (_keys.Remove(Paths.Key(path))) _countFiles = null; }
    internal bool Contains(string? path) => path is not null && _keys.Contains(Paths.Key(path));
    internal int Count(IReadOnlyList<string> files)
    {
        if (_keys.Count == 0) return 0;
        if (ReferenceEquals(files, _countFiles)) return _count;
        _count = files.Count(path => Contains(path));
        _countFiles = files;
        return _count;
    }
    internal bool AreAll(IReadOnlyList<string> files) => files.Count > 0 && Count(files) == files.Count;
    internal IReadOnlyList<string> Files(IReadOnlyList<string> files) => files.Where(Contains).ToArray();
}
