using MediaPlayer;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.App;

// The album on the lock screen, Control Center and CarPlay/Bluetooth/earbud buttons (the
// Android app's notification + MediaSession): Play, Pause, Next, Previous, Stop and seeking,
// all sent to AlbumPlayer, with the current track's title, album, artist and position shown.
public sealed class LockScreenControls
{
    private readonly AlbumPlayer _player;

    public LockScreenControls(AlbumPlayer player)
    {
        _player = player;
        var commands = MPRemoteCommandCenter.Shared;
        Handle(commands.PlayCommand, () =>
        {
            if (_player.State == PlaybackState.Paused) _player.Resume();
        });
        Handle(commands.PauseCommand, _player.Pause);
        Handle(commands.TogglePlayPauseCommand, _player.Toggle);
        Handle(commands.NextTrackCommand, _player.Next);
        Handle(commands.PreviousTrackCommand, _player.Previous);
        Handle(commands.StopCommand, _player.Stop);
        commands.ChangePlaybackPositionCommand.Enabled = true;
        commands.ChangePlaybackPositionCommand.AddTarget(e =>
        {
            if (_player.State == PlaybackState.Idle) return MPRemoteCommandHandlerStatus.NoActionableNowPlayingItem;
            _player.SeekTo(TimeSpan.FromSeconds(((MPChangePlaybackPositionCommandEvent)e).PositionTime));
            return MPRemoteCommandHandlerStatus.Success;
        });

        _player.Changed += Show;
    }

    private void Handle(MPRemoteCommand command, Action action)
    {
        command.Enabled = true;
        command.AddTarget(_ =>
        {
            if (_player.State == PlaybackState.Idle) return MPRemoteCommandHandlerStatus.NoActionableNowPlayingItem;
            action();
            return MPRemoteCommandHandlerStatus.Success;
        });
    }

    private void Show()
    {
        var center = MPNowPlayingInfoCenter.DefaultCenter;
        if (_player.State == PlaybackState.Idle)
        {
            center.NowPlaying = new MPNowPlayingInfo();
            return;
        }
        center.NowPlaying = new MPNowPlayingInfo
        {
            Title = _player.CurrentTitle,
            AlbumTitle = _player.AlbumName,
            Artist = _player.AlbumArtist,
            PlaybackDuration = _player.Duration.TotalSeconds,
            ElapsedPlaybackTime = _player.Position.TotalSeconds,
            PlaybackRate = _player.State == PlaybackState.Playing ? 1.0 : 0.0,
        };
    }
}
