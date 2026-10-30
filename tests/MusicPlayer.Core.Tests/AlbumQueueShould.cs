using MusicPlayer.Core;

namespace MusicPlayer.Core.Tests;

public class AlbumQueueShould
{
    private static AlbumQueue Queue() => new("k", ["1.mp3", "2.mp3"], ["One"]);

    [Fact]
    public void FallBackToTheFileName_WhenATitleIsMissing()
    {
        var queue = Queue();
        queue.Advance();

        Assert.Equal("2.mp3", queue.CurrentTitle);
    }

    [Fact]
    public void ReportDone_AfterTheLastTrack()
    {
        var queue = Queue();

        Assert.True(queue.Advance());
        Assert.False(queue.Advance());
        Assert.Null(queue.Current);
    }

    [Fact]
    public void StayOnTrackOne_WhenPreviousIsPressedThere()
    {
        var queue = Queue();

        Assert.False(queue.Previous());
        Assert.Equal(0, queue.Index);
    }

    [Fact]
    public void RefuseToJumpOutsideTheAlbum()
    {
        var queue = Queue();

        Assert.False(queue.JumpTo(5));
        Assert.Equal(0, queue.Index);
    }
}
