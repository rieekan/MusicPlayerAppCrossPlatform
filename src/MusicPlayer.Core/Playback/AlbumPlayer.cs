namespace MusicPlayer.Core.Playback;

public enum PlaybackState { Idle, Playing, Paused }

// Plays one album from the album grid's Play button or the Album Track List (the Android
// app's AlbumPlaybackService, without the Android parts). Controls: Play/Pause, Next,
// Previous (restarts the track after 3 seconds in, else goes back one), Seek and Stop. The
// album plays through once and stops; a file that can't be opened is skipped.
public sealed class AlbumPlayer
{
    public static readonly TimeSpan RestartThreshold = TimeSpan.FromSeconds(3);

    private readonly IAudioEngine _engine;
    private AlbumQueue? _queue;
    private IAudioTrack? _track;
    private bool _resumeAfterInterruption;

    public AlbumPlayer(IAudioEngine engine)
    {
        _engine = engine;
        _engine.InterruptionBegan += OnInterruptionBegan;
        _engine.InterruptionEnded += OnInterruptionEnded;
        _engine.OutputLost += Pause;
    }

    // Fires on every state change and every track change.
    public event Action? Changed;

    public PlaybackState State { get; private set; } = PlaybackState.Idle;
    public string? AlbumKey => _queue?.AlbumKey;
    public string? AlbumName { get; private set; }
    public string? AlbumArtist { get; private set; }
    public int CurrentIndex => _queue?.Index ?? -1;
    public string? CurrentTitle => _queue?.CurrentTitle;
    public TimeSpan Position => State != PlaybackState.Idle && _track != null ? _track.Position : TimeSpan.Zero;
    public TimeSpan Duration => State != PlaybackState.Idle && _track != null ? _track.Duration : TimeSpan.Zero;

    public bool IsPlayingAlbum(string albumKey) => State != PlaybackState.Idle && _queue != null && _queue.IsFor(albumKey);

    public void PlayAlbum(Album album) => PlayAlbumFrom(album, 0);

    // Starts the album from any track - a tap on a row in the Album Track List.
    public void PlayAlbumFrom(Album album, int index)
    {
        ReleaseTrack();
        _queue = new AlbumQueue(album.Key, album.TrackPaths, album.TrackTitles);
        _queue.JumpTo(index);
        AlbumName = album.Name;
        AlbumArtist = album.Artist;
        PlayCurrentOrAdvance();
    }

    public void Toggle()
    {
        if (State == PlaybackState.Playing) Pause();
        else if (State == PlaybackState.Paused) Resume();
    }

    public void Pause()
    {
        if (State != PlaybackState.Playing || _track == null) return;
        _track.Pause();
        _resumeAfterInterruption = false; // an explicit pause - the end of an interruption shouldn't override it
        SetState(PlaybackState.Paused);
    }

    public void Resume()
    {
        if (State != PlaybackState.Paused || _track == null) return;
        _track.Play();
        SetState(PlaybackState.Playing);
    }

    public void Next()
    {
        if (State == PlaybackState.Idle || _queue == null) return;
        ReleaseTrack();
        if (_queue.Advance()) PlayCurrentOrAdvance();
        else Stop();
    }

    // More than 3 seconds into the track restarts it; within the first 3 seconds goes back a
    // track, so a quick double tap steps back. Track 1 always restarts.
    public void Previous()
    {
        if (State == PlaybackState.Idle || _queue == null || _track == null) return;
        if (_track.Position > RestartThreshold || !_queue.Previous())
        {
            _track.Position = TimeSpan.Zero;
            if (State == PlaybackState.Paused) Resume();
            else SetState(PlaybackState.Playing);
            return;
        }
        ReleaseTrack();
        PlayCurrentOrAdvance();
    }

    public void SeekTo(TimeSpan position)
    {
        if (State == PlaybackState.Idle || _track == null) return;
        _track.Position = position;
        Changed?.Invoke();
    }

    public void Stop()
    {
        ReleaseTrack();
        _queue = null;
        AlbumName = null;
        AlbumArtist = null;
        _resumeAfterInterruption = false;
        SetState(PlaybackState.Idle);
    }

    private void PlayCurrentOrAdvance()
    {
        while (_queue?.Current is { } path)
        {
            var track = _engine.Open(path);
            if (track != null)
            {
                _track = track;
                _track.Finished += OnTrackFinished;
                _track.Play();
                SetState(PlaybackState.Playing);
                return;
            }
            _queue.Advance();
        }
        Stop();
    }

    private void OnTrackFinished()
    {
        ReleaseTrack();
        if (_queue != null && _queue.Advance()) PlayCurrentOrAdvance();
        else Stop();
    }

    private void OnInterruptionBegan()
    {
        if (State != PlaybackState.Playing || _track == null) return;
        _track.Pause();
        SetState(PlaybackState.Paused);
        _resumeAfterInterruption = true;
    }

    private void OnInterruptionEnded(bool shouldResume)
    {
        if (_resumeAfterInterruption && shouldResume) Resume();
        _resumeAfterInterruption = false;
    }

    private void ReleaseTrack()
    {
        if (_track == null) return;
        _track.Finished -= OnTrackFinished;
        _track.Dispose();
        _track = null;
    }

    private void SetState(PlaybackState state)
    {
        State = state;
        Changed?.Invoke();
    }
}
