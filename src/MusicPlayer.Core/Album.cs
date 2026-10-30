namespace MusicPlayer.Core;

// One album tile: the tracks on the phone grouped by their album tag (the Android app's Album).
public sealed class Album
{
    public required string Name { get; init; }
    public required string Artist { get; init; }
    public byte[]? CoverArt { get; set; }

    // Sorted by track number. TrackTitles is parallel to TrackPaths (same index) - the title
    // tag, falling back to the file name without its extension.
    public List<string> TrackPaths { get; } = new();
    public List<string> TrackTitles { get; } = new();

    // Album name alone isn't unique (two artists can each have a "Greatest Hits"), so the
    // key pairs Artist with Album, joined by a character neither one can contain.
    public static string KeyOf(string? artist, string? album) => (artist ?? "") + "\u0000" + (album ?? "");

    public string Key => KeyOf(Artist, Name);
}
