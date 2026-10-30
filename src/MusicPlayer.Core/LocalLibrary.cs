using System.Text.RegularExpressions;

namespace MusicPlayer.Core;

public interface ILocalLibrary
{
    // Every audio file under the music folders, grouped into albums. Slow (reads every
    // file's tags) - call it off the UI thread.
    List<Album> Scan();
}

// Groups the files by their album tag, falling back to the containing folder's name when a
// file has none (an untagged rip organized by folder) - the same rules as the Android app's
// buildAlbums, including keying albums by name alone.
public sealed class LocalLibrary : ILocalLibrary
{
    private static readonly string[] AudioExtensions = [".mp3", ".m4a", ".mp4"];
    private static readonly Regex Extension = new(@"\.(mp3|m4a|mp4|wav|webm)$", RegexOptions.IgnoreCase);

    private readonly IReadOnlyList<string> _roots;
    private readonly ITrackTagReader _tags;
    private readonly IAlbumArtStore _artStore;

    public LocalLibrary(IReadOnlyList<string> roots, ITrackTagReader tags, IAlbumArtStore artStore)
    {
        _roots = roots;
        _tags = tags;
        _artStore = artStore;
    }

    public List<Album> Scan()
    {
        var files = _roots.SelectMany(FindAudio).ToList();
        var albums = BuildAlbums(files);
        foreach (var album in albums)
        {
            album.CoverArt ??= _artStore.Load(album);
        }
        return albums;
    }

    private static IEnumerable<string> FindAudio(string root)
    {
        if (!Directory.Exists(root)) return [];
        var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = true };
        return Directory.EnumerateFiles(root, "*", options)
            .Where(f => AudioExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase));
    }

    private List<Album> BuildAlbums(List<string> files)
    {
        var byName = new Dictionary<string, Album>();
        var order = new List<Album>();
        var trackNumbers = new Dictionary<string, int?>();
        var titles = new Dictionary<string, string>();

        foreach (string file in files)
        {
            var tags = _tags.Read(file);
            string albumName = !string.IsNullOrWhiteSpace(tags.Album)
                ? tags.Album
                : Path.GetFileName(Path.GetDirectoryName(file)) ?? "Unknown Album";
            string artist = !string.IsNullOrWhiteSpace(tags.Artist) ? tags.Artist : "Unknown Artist";
            string title = !string.IsNullOrWhiteSpace(tags.Title) ? tags.Title : Extension.Replace(Path.GetFileName(file), "");

            if (!byName.TryGetValue(albumName, out var album))
            {
                album = new Album { Name = albumName, Artist = artist };
                byName[albumName] = album;
                order.Add(album);
            }
            album.CoverArt ??= tags.Picture;
            album.TrackPaths.Add(file);
            trackNumbers[file] = tags.TrackNumber;
            titles[file] = title;
        }

        foreach (var album in order)
        {
            // Untagged tracks sort after tagged ones, in scan order (a stable sort).
            var sorted = album.TrackPaths.OrderBy(p => trackNumbers[p] ?? int.MaxValue).ToList();
            album.TrackPaths.Clear();
            album.TrackPaths.AddRange(sorted);
            album.TrackTitles.AddRange(sorted.Select(p => titles[p]));
        }
        return order;
    }
}
