using MusicPlayer.Core;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.Core.Tests;

public class AlbumPlayerShould
{
    private sealed class FakeTrack : IAudioTrack
    {
        public FakeTrack(string path) { Path = path; }
        public string Path { get; }
        public bool Playing { get; private set; }
        public bool Disposed { get; private set; }
        public void Play() => Playing = true;
        public void Pause() => Playing = false;
        public TimeSpan Position { get; set; }
        public TimeSpan Duration => TimeSpan.FromMinutes(3);
        public bool Looping { get; set; }
        public event Action? Finished;
        public void Finish() => Finished?.Invoke();
        public void Dispose() => Disposed = true;
    }

    private sealed class FakeEngine : IAudioEngine
    {
        public HashSet<string> Unplayable { get; } = new();
        public List<FakeTrack> Opened { get; } = new();
        public FakeTrack Last => Opened[^1];

        public IAudioTrack? Open(string path)
        {
            if (Unplayable.Contains(path)) return null;
            var track = new FakeTrack(path);
            Opened.Add(track);
            return track;
        }

        public event Action? InterruptionBegan;
        public event Action<bool>? InterruptionEnded;
        public event Action? OutputLost;
        public void Interrupt() => InterruptionBegan?.Invoke();
        public void EndInterruption(bool shouldResume) => InterruptionEnded?.Invoke(shouldResume);
        public void LoseOutput() => OutputLost?.Invoke();
    }

    private static Album ThreeTracks()
    {
        var album = new Album { Name = "Mezzanine", Artist = "Massive Attack" };
        album.TrackPaths.AddRange(["1.mp3", "2.mp3", "3.mp3"]);
        album.TrackTitles.AddRange(["Angel", "Risingson", "Teardrop"]);
        return album;
    }

    [Fact]
    public void PlayTheAlbumThroughOnceThenStop()
    {
        var engine = new FakeEngine();
        var player = new AlbumPlayer(engine);

        player.PlayAlbum(ThreeTracks());
        Assert.Equal("Angel", player.CurrentTitle);
        engine.Last.Finish();
        engine.Last.Finish();
        Assert.Equal("Teardrop", player.CurrentTitle);
        engine.Last.Finish();

        Assert.Equal(PlaybackState.Idle, player.State);
        Assert.All(engine.Opened, t => Assert.True(t.Disposed));
    }

    [Fact]
    public void SkipATrackThatCantBeOpened()
    {
        var engine = new FakeEngine();
        engine.Unplayable.Add("2.mp3");
        var player = new AlbumPlayer(engine);

        player.PlayAlbum(ThreeTracks());
        engine.Last.Finish();

        Assert.Equal("Teardrop", player.CurrentTitle);
        Assert.Equal(PlaybackState.Playing, player.State);
    }

    [Fact]
    public void RestartTheTrack_WhenPreviousIsPressedAfterThreeSeconds()
    {
        var engine = new FakeEngine();
        var player = new AlbumPlayer(engine);
        player.PlayAlbumFrom(ThreeTracks(), 1);
        engine.Last.Position = TimeSpan.FromSeconds(10);

        player.Previous();

        Assert.Equal("Risingson", player.CurrentTitle);
        Assert.Equal(TimeSpan.Zero, engine.Last.Position);
    }

    [Fact]
    public void GoBackATrack_WhenPreviousIsPressedInTheFirstThreeSeconds()
    {
        var engine = new FakeEngine();
        var player = new AlbumPlayer(engine);
        player.PlayAlbumFrom(ThreeTracks(), 1);
        engine.Last.Position = TimeSpan.FromSeconds(1);

        player.Previous();

        Assert.Equal("Angel", player.CurrentTitle);
        Assert.Equal("1.mp3", engine.Last.Path);
    }

    [Fact]
    public void PauseAndResume_AroundAPhoneCall()
    {
        var engine = new FakeEngine();
        var player = new AlbumPlayer(engine);
        player.PlayAlbum(ThreeTracks());

        engine.Interrupt();
        Assert.Equal(PlaybackState.Paused, player.State);
        engine.EndInterruption(shouldResume: true);

        Assert.Equal(PlaybackState.Playing, player.State);
        Assert.True(engine.Last.Playing);
    }

    [Fact]
    public void StayPaused_AfterAnInterruption_WhenTheUserHadPaused()
    {
        var engine = new FakeEngine();
        var player = new AlbumPlayer(engine);
        player.PlayAlbum(ThreeTracks());
        player.Pause();

        engine.Interrupt();
        engine.EndInterruption(shouldResume: true);

        Assert.Equal(PlaybackState.Paused, player.State);
    }

    [Fact]
    public void Pause_WhenHeadphonesAreUnplugged()
    {
        var engine = new FakeEngine();
        var player = new AlbumPlayer(engine);
        player.PlayAlbum(ThreeTracks());

        engine.LoseOutput();

        Assert.Equal(PlaybackState.Paused, player.State);
        Assert.False(engine.Last.Playing);
    }

    [Fact]
    public void KnowWhichAlbumItIsPlaying()
    {
        var player = new AlbumPlayer(new FakeEngine());
        var album = ThreeTracks();

        player.PlayAlbum(album);

        Assert.True(player.IsPlayingAlbum(Album.KeyOf("Massive Attack", "Mezzanine")));
        Assert.False(player.IsPlayingAlbum(Album.KeyOf("Someone Else", "Mezzanine")));
    }
}
