namespace MusicPlayer.Core;

// The tags the album grid needs from one audio file. Any of them may be missing.
public sealed record TrackTags(string? Album, string? Artist, string? Title, byte[]? Picture, int? TrackNumber)
{
    public static readonly TrackTags None = new(null, null, null, null, null);
}

public interface ITrackTagReader
{
    // TrackTags.None when the file can't be read - an unreadable file still shows up,
    // named after its folder and file.
    TrackTags Read(string path);
}

public sealed class TagLibTagReader : ITrackTagReader
{
    public TrackTags Read(string path)
    {
        try
        {
            using var file = TagLib.File.Create(path);
            var tag = file.Tag;
            byte[]? picture = tag.Pictures.Length > 0 ? tag.Pictures[0].Data.Data : null;
            return new TrackTags(tag.Album, tag.FirstPerformer, tag.Title, picture, tag.Track > 0 ? (int)tag.Track : null);
        }
        catch (Exception)
        {
            return TrackTags.None;
        }
    }
}
