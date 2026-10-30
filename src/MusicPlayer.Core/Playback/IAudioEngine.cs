namespace MusicPlayer.Core.Playback;

// The platform's audio player (AVAudioPlayer on iPhone) behind a small contract, so the
// album playback rules (AlbumPlayer) are plain .NET and testable.
public interface IAudioEngine
{
    // Null when the file can't be played.
    IAudioTrack? Open(string path);

    // Another app or a phone call took the audio (Began), and gave it back (Ended, with
    // whether the system suggests resuming).
    event Action? InterruptionBegan;
    event Action<bool>? InterruptionEnded;

    // Headphones unplugged or Bluetooth disconnected.
    event Action? OutputLost;
}

public interface IAudioTrack : IDisposable
{
    void Play();
    void Pause();
    TimeSpan Position { get; set; }
    TimeSpan Duration { get; }
    bool Looping { get; set; }

    // The track played to its end (never fires while Looping).
    event Action? Finished;
}
