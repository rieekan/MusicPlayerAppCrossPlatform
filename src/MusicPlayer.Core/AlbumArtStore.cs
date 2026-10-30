using System.Security.Cryptography;
using System.Text;

namespace MusicPlayer.Core;

// Cover art fetched from MusicAdmin (IMusicServer.FetchArtAsync) for albums whose own files
// carry none, kept on the phone so each album is asked for once (Android DEF-13).
public interface IAlbumArtStore
{
    byte[]? Load(Album album);
    // The server said it has no art for this album within the last 7 days.
    bool RecentlyMissing(Album album);
    void Save(Album album, byte[] art);
    void MarkMissing(Album album);
}

// One file per album, named by a hash of its artist + name: "<hash>.img" holds the art;
// "<hash>.none" records that the server had none, honoured for MissingRetry before the album
// is asked again (art can appear on the server later).
public sealed class AlbumArtStore : IAlbumArtStore
{
    public static readonly TimeSpan MissingRetry = TimeSpan.FromDays(7);

    private readonly string _folder;
    private readonly TimeProvider _clock;

    public AlbumArtStore(string folder, TimeProvider clock)
    {
        _folder = folder;
        _clock = clock;
    }

    public byte[]? Load(Album album)
    {
        string path = PathFor(album, ".img");
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    public bool RecentlyMissing(Album album)
    {
        string path = PathFor(album, ".none");
        return File.Exists(path) && _clock.GetUtcNow().UtcDateTime - File.GetLastWriteTimeUtc(path) < MissingRetry;
    }

    public void Save(Album album, byte[] art)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(PathFor(album, ".img"), art);
        File.Delete(PathFor(album, ".none"));
    }

    public void MarkMissing(Album album)
    {
        Directory.CreateDirectory(_folder);
        string path = PathFor(album, ".none");
        File.WriteAllBytes(path, []);
        File.SetLastWriteTimeUtc(path, _clock.GetUtcNow().UtcDateTime);
    }

    private string PathFor(Album album, string extension)
    {
        byte[] digest = SHA1.HashData(Encoding.UTF8.GetBytes((album.Artist + "|" + album.Name).ToLowerInvariant()));
        return Path.Combine(_folder, Convert.ToHexStringLower(digest) + extension);
    }
}
