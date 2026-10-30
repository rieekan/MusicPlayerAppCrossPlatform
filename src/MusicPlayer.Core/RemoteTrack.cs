namespace MusicPlayer.Core;

// One track from MusicAdmin's api/sync/media-index - only the fields the new-music
// diff and download need.
public sealed record RemoteTrack(string Artist, string? Album, string Title, string? DateAdded)
{
    public string AlbumOrDefault => string.IsNullOrWhiteSpace(Album) ? "(no album)" : Album;

    // No incomplete .mp3 files in the app (Bryan, 2026-09-21): a track missing
    // Artist, Album or Title in the server's own index is never offered for download.
    public bool HasCompleteMetadata =>
        !string.IsNullOrWhiteSpace(Artist) && !string.IsNullOrWhiteSpace(Album) && !string.IsNullOrWhiteSpace(Title);
}
