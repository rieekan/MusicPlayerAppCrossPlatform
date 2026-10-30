using Microsoft.Extensions.Time.Testing;
using MusicPlayer.Core;

namespace MusicPlayer.Core.Tests;

// LocalLibrary, NewMusicFinder, AlbumArtStore and DownloadLocation, on a temporary folder.
public sealed class LibraryShould : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "musicplayer-tests-" + Guid.NewGuid().ToString("N"));

    public LibraryShould()
    {
        Directory.CreateDirectory(_root);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private sealed class FakeTags : ITrackTagReader
    {
        public Dictionary<string, TrackTags> ByName { get; } = new();
        public TrackTags Read(string path) => ByName.TryGetValue(Path.GetFileName(path), out var t) ? t : TrackTags.None;
    }

    private string AddFile(string relative)
    {
        string path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [1]);
        return path;
    }

    private AlbumArtStore ArtStore(FakeTimeProvider? clock = null) => new(Path.Combine(_root, "art"), clock ?? new FakeTimeProvider());

    [Fact]
    public void GroupTracksByAlbumTag_InTrackNumberOrder()
    {
        AddFile("a/02.mp3");
        AddFile("b/01.mp3");
        AddFile("a/untagged-number.mp3");
        var tags = new FakeTags();
        tags.ByName["02.mp3"] = new TrackTags("Mezzanine", "Massive Attack", "Risingson", null, 2);
        tags.ByName["01.mp3"] = new TrackTags("Mezzanine", "Massive Attack", "Angel", [9], 1);
        tags.ByName["untagged-number.mp3"] = new TrackTags("Mezzanine", "Massive Attack", "Teardrop", null, null);

        var albums = new LocalLibrary([_root], tags, ArtStore()).Scan();

        var album = Assert.Single(albums);
        Assert.Equal(["Angel", "Risingson", "Teardrop"], album.TrackTitles);
        Assert.Equal(new byte[] { 9 }, album.CoverArt);
    }

    [Fact]
    public void NameAnUntaggedFile_AfterItsFolderAndFile()
    {
        AddFile("Spot/Moon, June, Spoon.mp3");

        var album = Assert.Single(new LocalLibrary([_root], new FakeTags(), ArtStore()).Scan());

        Assert.Equal("Spot", album.Name);
        Assert.Equal("Unknown Artist", album.Artist);
        Assert.Equal("Moon, June, Spoon", album.TrackTitles[0]);
    }

    [Fact]
    public void IgnoreFilesThatArentAudio()
    {
        AddFile("x/cover.jpg");
        AddFile("x/notes.txt");

        Assert.Empty(new LocalLibrary([_root], new FakeTags(), ArtStore()).Scan());
    }

    [Fact]
    public void UseStoredArt_ForAnAlbumWithNoneOfItsOwn()
    {
        AddFile("Spot/a.mp3");
        var store = ArtStore();
        store.Save(new Album { Name = "Spot", Artist = "Unknown Artist" }, [7, 7]);

        var album = Assert.Single(new LocalLibrary([_root], new FakeTags(), store).Scan());

        Assert.Equal(new byte[] { 7, 7 }, album.CoverArt);
    }

    [Fact]
    public void AskAgainForMissingArt_AfterSevenDays()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var store = ArtStore(clock);
        var album = new Album { Name = "Spot", Artist = "Spot" };

        store.MarkMissing(album);
        Assert.True(store.RecentlyMissing(album));
        clock.Advance(TimeSpan.FromDays(8));

        Assert.False(store.RecentlyMissing(album));
    }

    [Fact]
    public void OfferOnlyCompleteTracksNotOnThePhone_NewestFirst()
    {
        var local = new Album { Name = "Mezzanine", Artist = "Massive Attack" };
        local.TrackTitles.Add("Angel");
        RemoteTrack[] remote =
        [
            new("massive attack", " Mezzanine ", "ANGEL", "2026-01-01"),
            new("Massive Attack", "Mezzanine", "Teardrop", "2026-02-01"),
            new("Massive Attack", "Mezzanine", "Risingson", "2026-03-01"),
            new("Massive Attack", null, "Unfinished Sympathy", "2026-04-01"),
        ];

        var found = new NewMusicFinder().Find([local], remote);

        Assert.Equal(["Risingson", "Teardrop"], found.Select(t => t.Title));
    }

    [Fact]
    public void SaveADownload_AsArtistAlbumTitle_WithUnsafeCharactersReplaced()
    {
        var location = new DownloadLocation(_root);

        string path = location.PathFor(new RemoteTrack("AC/DC", "Who Made Who?", "D.T.", null));

        Assert.Equal(Path.Combine(_root, "AC-DC", "Who Made Who-", "D.T..mp3"), path);
    }
}
