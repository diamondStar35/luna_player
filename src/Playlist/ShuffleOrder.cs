using System.Collections;

namespace LunaPlayer.Playlist;

/// <summary>Maintains one stable random permutation of playlist indexes and the current position within
/// that permutation. Adding or removing entries repairs the existing order without reshuffling survivors.
/// </summary>
internal sealed class ShuffleOrder
{
    private readonly List<int> _indexes = [];
    private readonly Dictionary<int, int> _positions = [];
    private bool _positionsDirty;

    internal int Position { get; set; } = -1;
    internal int Count => _indexes.Count;
    internal int this[int position] => _indexes[position];

    internal IReadOnlyList<T> Arrange<T>(IReadOnlyList<T> files)
        => new OrderedItems<T>(this, files);

    internal int IndexOf(int fileIndex)
    {
        if (_positionsDirty)
        {
            _positions.Clear();
            for (var index = 0; index < _indexes.Count; index++) _positions[_indexes[index]] = index;
            _positionsDirty = false;
        }
        return _positions.GetValueOrDefault(fileIndex, -1);
    }
    internal int[] Snapshot() => _indexes.ToArray();

    internal void Insert(int fileIndex)
    {
        _indexes.Insert(Random.Shared.Next(_indexes.Count + 1), fileIndex);
        _positionsDirty = true;
    }

    internal void Replace(IEnumerable<int> indexes)
    {
        _indexes.Clear();
        _indexes.AddRange(indexes);
        _positionsDirty = true;
    }

    internal void Create(int fileCount, int currentIndex)
    {
        Clear();
        if (currentIndex < 0 || currentIndex >= fileCount)
            return;
        for (var index = 0; index < fileCount; index++)
            _indexes.Add(index);
        for (var index = _indexes.Count - 1; index > 0; index--)
        {
            var target = Random.Shared.Next(index + 1);
            (_indexes[index], _indexes[target]) = (_indexes[target], _indexes[index]);
        }
        _positionsDirty = true;
        Position = IndexOf(currentIndex);
    }

    internal void Sync(int fileCount, int currentIndex)
    {
        // Only structural edits can invalidate the permutation. Moving between entries reuses it.
        if (_positionsDirty || _indexes.Count != fileCount) Repair(fileCount);
        Position = IndexOf(currentIndex);
    }

    internal void RemoveFile(int removedIndex)
    {
        _positionsDirty = true;
        _indexes.Remove(removedIndex);
        for (var index = 0; index < _indexes.Count; index++)
        {
            if (_indexes[index] > removedIndex)
                _indexes[index]--;
        }
    }

    internal void Clear()
    {
        _indexes.Clear();
        _positions.Clear();
        _positionsDirty = false;
        Position = -1;
    }

    private void Repair(int fileCount)
    {
        _positionsDirty = true;
        var seen = new HashSet<int>();
        _indexes.RemoveAll(index => index < 0 || index >= fileCount || !seen.Add(index));
        for (var index = 0; index < fileCount; index++)
        {
            if (!seen.Contains(index))
                _indexes.Insert(Random.Shared.Next(_indexes.Count + 1), index);
        }
    }

    private sealed class OrderedItems<T>(ShuffleOrder order, IReadOnlyList<T> files) : IReadOnlyList<T>
    {
        public int Count => order.Count;
        public T this[int index] => files[order[index]];
        public IEnumerator<T> GetEnumerator()
        {
            for (var index = 0; index < Count; index++) yield return this[index];
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
