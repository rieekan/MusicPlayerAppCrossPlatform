namespace MusicPlayer.Core;

// The track order for one album's Play button. Tracks arrive already sorted by track number
// (LocalLibrary), so this only walks them from track 1 to the last, then reports "done".
public sealed class AlbumQueue
{
    private readonly List<string> _paths;
    private readonly List<string> _titles;

    public AlbumQueue(string albumKey, IEnumerable<string> paths, IEnumerable<string> titles)
    {
        AlbumKey = albumKey;
        _paths = paths.ToList();
        _titles = titles.ToList();
    }

    public string AlbumKey { get; }
    public int Index { get; private set; }
    public int Count => _paths.Count;
    public bool IsFor(string key) => AlbumKey == key;

    public string? Current => Index < _paths.Count ? _paths[Index] : null;

    // Falls back to the file name when the parallel titles list is short.
    public string? CurrentTitle
    {
        get
        {
            string? path = Current;
            if (path == null) return null;
            return Index < _titles.Count ? _titles[Index] : Path.GetFileName(path);
        }
    }

    // Moves to the next track. Returns false (and stays past the end) after the last track,
    // so the album plays through once and stops rather than looping.
    public bool Advance()
    {
        if (Index < _paths.Count) Index++;
        return Index < _paths.Count;
    }

    // Steps back one track. Returns false on track 1, which it stays on - the caller
    // restarts track 1 instead.
    public bool Previous()
    {
        if (Index > 0 && Index <= _paths.Count)
        {
            Index--;
            return true;
        }
        return false;
    }

    // Starts from any track (a tap on a row in the Album Track List). Returns false, and
    // leaves the position alone, for an index outside the album.
    public bool JumpTo(int index)
    {
        if (index < 0 || index >= _paths.Count) return false;
        Index = index;
        return true;
    }
}
