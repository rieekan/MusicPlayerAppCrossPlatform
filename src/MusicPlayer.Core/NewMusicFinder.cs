namespace MusicPlayer.Core;

// The server's tracks that aren't on the phone yet, matched on Artist + Album + Title
// (case and surrounding spaces ignored), newest first. Tracks missing any of the three in the
// server's index are never offered.
public sealed class NewMusicFinder
{
    public List<RemoteTrack> Find(IEnumerable<Album> local, IEnumerable<RemoteTrack> remote)
    {
        var have = new HashSet<string>();
        foreach (var album in local)
        {
            foreach (string title in album.TrackTitles)
            {
                have.Add(KeyOf(album.Artist, album.Name, title));
            }
        }

        // dateAdded is an ISO-8601 UTC string, which sorts the same as chronologically.
        return remote
            .Where(t => t.HasCompleteMetadata && !have.Contains(KeyOf(t.Artist, t.AlbumOrDefault, t.Title)))
            .OrderByDescending(t => t.DateAdded ?? "", StringComparer.Ordinal)
            .ToList();
    }

    private static string KeyOf(string? artist, string? album, string? title) =>
        Norm(artist) + "|" + Norm(album) + "|" + Norm(title);

    private static string Norm(string? s) => (s ?? "").Trim().ToLowerInvariant();
}
