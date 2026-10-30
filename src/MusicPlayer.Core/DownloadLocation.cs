namespace MusicPlayer.Core;

// Where a downloaded track is saved: <root>/<Artist>/<Album>/<Title>.mp3, each part with the
// characters Windows and FAT file systems refuse replaced by "-" (the same set as
// MediaFileNaming.Sanitize in BLPC.MediaManager.Core).
public sealed class DownloadLocation
{
    private const string Invalid = "\\/:*?\"<>|";

    public DownloadLocation(string root)
    {
        Root = root;
    }

    public string Root { get; }

    public string PathFor(RemoteTrack track) =>
        Path.Combine(Root, Sanitize(track.Artist), Sanitize(track.AlbumOrDefault), Sanitize(track.Title) + ".mp3");

    private static string Sanitize(string name) =>
        new(name.Select(c => Invalid.Contains(c) ? '-' : c).ToArray());
}
