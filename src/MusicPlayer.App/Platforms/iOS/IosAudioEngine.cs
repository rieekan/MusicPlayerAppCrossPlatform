using AVFoundation;
using Foundation;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.App;

// AVAudioPlayer behind IAudioEngine. The audio session's Playback category (with Info.plist's
// UIBackgroundModes "audio") keeps playback going with the screen locked or the app in the
// background, and ignores the ring/silent switch, as a music app should.
public sealed class IosAudioEngine : IAudioEngine
{
    private readonly NSObject _interruptionObserver;
    private readonly NSObject _routeObserver;

    public IosAudioEngine()
    {
        var session = AVAudioSession.SharedInstance();
        var error = session.SetCategory(AVAudioSessionCategory.Playback);
        if (error != null) throw new InvalidOperationException("Couldn't set up audio playback: " + error.LocalizedDescription);

        _interruptionObserver = AVAudioSession.Notifications.ObserveInterruption((_, e) =>
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (e.InterruptionType == AVAudioSessionInterruptionType.Began) InterruptionBegan?.Invoke();
                else InterruptionEnded?.Invoke(e.Option == AVAudioSessionInterruptionOptions.ShouldResume);
            }));
        _routeObserver = AVAudioSession.Notifications.ObserveRouteChange((_, e) =>
        {
            if (e.Reason == AVAudioSessionRouteChangeReason.OldDeviceUnavailable)
                MainThread.BeginInvokeOnMainThread(() => OutputLost?.Invoke());
        });
    }

    public event Action? InterruptionBegan;
    public event Action<bool>? InterruptionEnded;
    public event Action? OutputLost;

    public IAudioTrack? Open(string path)
    {
        var player = AVAudioPlayer.FromUrl(NSUrl.FromFilename(path), out var error);
        if (player == null || error != null || !player.PrepareToPlay()) return null;
        AVAudioSession.SharedInstance().SetActive(true, out _);
        return new IosAudioTrack(player);
    }

    private sealed class IosAudioTrack : IAudioTrack
    {
        private readonly AVAudioPlayer _player;

        public IosAudioTrack(AVAudioPlayer player)
        {
            _player = player;
            _player.FinishedPlaying += OnFinished;
        }

        public event Action? Finished;

        public void Play() => _player.Play();
        public void Pause() => _player.Pause();

        public TimeSpan Position
        {
            get => TimeSpan.FromSeconds(_player.CurrentTime);
            set => _player.CurrentTime = value.TotalSeconds;
        }

        public TimeSpan Duration => TimeSpan.FromSeconds(_player.Duration);

        public bool Looping
        {
            get => _player.NumberOfLoops != 0;
            set => _player.NumberOfLoops = value ? -1 : 0;
        }

        public void Dispose()
        {
            _player.FinishedPlaying -= OnFinished;
            _player.Stop();
            _player.Dispose();
        }

        private void OnFinished(object? sender, AVStatusEventArgs e) =>
            MainThread.BeginInvokeOnMainThread(() => Finished?.Invoke());
    }
}
