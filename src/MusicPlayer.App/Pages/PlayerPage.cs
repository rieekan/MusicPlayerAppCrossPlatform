using MusicPlayer.Core;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.App.Pages;

// The single-track player (the Android app's PlayerActivity): one track with a seek bar,
// elapsed and total time, Play/Pause, Previous/Next (wrapping around the album) and Loop.
// Opening it pauses album playback so the two never play over each other; leaving it stops
// the track.
public sealed class PlayerPage : ContentPage
{
    private readonly Album _album;
    private readonly AlbumPlayer _albumPlayer;
    private readonly IAudioEngine _engine;
    private readonly Label _name;
    private readonly Label _elapsed;
    private readonly Label _total;
    private readonly Slider _seek;
    private readonly Button _play;
    private readonly Button _loop;
    private readonly ToastPresenter _toast;
    private IAudioTrack? _track;
    private IDispatcherTimer? _timer;
    private int _position;
    private bool _looping;
    private bool _seeking;
    private bool _resumeAfterInterruption;
    private bool _playing;

    public PlayerPage(Album album, int index, AlbumPlayer albumPlayer, IAudioEngine engine)
    {
        _album = album;
        _albumPlayer = albumPlayer;
        _engine = engine;
        _position = index;

        Title = "Now Playing";
        BackgroundImageSource = "player_bg.jpg";
        BackgroundColor = Palette.Black;

        _name = new Label { TextColor = Palette.White, FontSize = 20, HorizontalTextAlignment = TextAlignment.Center, LineBreakMode = LineBreakMode.TailTruncation, Margin = new Thickness(20, 0) };
        _elapsed = new Label { TextColor = Palette.White, Text = Time(TimeSpan.Zero) };
        _total = new Label { TextColor = Palette.White, Text = Time(TimeSpan.Zero), HorizontalOptions = LayoutOptions.End };
        _seek = new Slider { Margin = new Thickness(20, 0), MinimumTrackColor = Palette.ElectricBlue, MaximumTrackColor = Palette.MediumFeldgrau, ThumbColor = Palette.White };
        _seek.DragStarted += (_, _) => _seeking = true;
        _seek.DragCompleted += (_, _) =>
        {
            _seeking = false;
            if (_track != null) _track.Position = TimeSpan.FromSeconds(_seek.Value);
        };

        _play = ControlButton(AlbumTile.PauseGlyph, 34);
        var previous = ControlButton("⏮︎", 26);
        var next = ControlButton("⏭︎", 26);
        _loop = ControlButton("\U0001F501︎", 24);
        _play.Clicked += (_, _) => TogglePlay();
        previous.Clicked += (_, _) => Open((_position - 1 + _album.TrackPaths.Count) % _album.TrackPaths.Count);
        next.Clicked += (_, _) => Open((_position + 1) % _album.TrackPaths.Count);
        _loop.Clicked += (_, _) =>
        {
            _looping = !_looping;
            if (_track != null) _track.Looping = _looping;
            UpdateLoopTint();
        };
        UpdateLoopTint();

        var times = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }, Margin = new Thickness(20, 0) };
        times.Add(_elapsed, 0);
        times.Add(_total, 1);

        var root = new Grid { RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        root.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _name } }, 0, 0);
        root.Add(new VerticalStackLayout
        {
            Padding = new Thickness(0, 0, 0, 40),
            Spacing = 8,
            Children =
            {
                _seek,
                times,
                new HorizontalStackLayout { HorizontalOptions = LayoutOptions.Center, Spacing = 24, Children = { previous, _play, next, _loop } },
            },
        }, 0, 1);
        Content = root;
        _toast = new ToastPresenter(root);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_track != null) return;
        _albumPlayer.Pause();
        _engine.InterruptionBegan += OnInterruptionBegan;
        _engine.InterruptionEnded += OnInterruptionEnded;
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(250);
        _timer.Tick += (_, _) => UpdatePosition();
        _timer.Start();
        Open(_position);
    }

    protected override void OnDisappearing()
    {
        // Back to the track list (this page is only ever pushed, never covered).
        _timer?.Stop();
        _engine.InterruptionBegan -= OnInterruptionBegan;
        _engine.InterruptionEnded -= OnInterruptionEnded;
        ReleaseTrack();
        base.OnDisappearing();
    }

    private static Button ControlButton(string glyph, double size) => new()
    {
        Text = glyph,
        FontSize = size,
        WidthRequest = 64,
        HeightRequest = 64,
        Padding = 0,
        BackgroundColor = Colors.Transparent,
        TextColor = Palette.White,
    };

    private void Open(int index)
    {
        ReleaseTrack();
        _position = index;
        string path = _album.TrackPaths[index];
        _name.Text = Path.GetFileName(path);
        _track = _engine.Open(path);
        if (_track == null)
        {
            ShowPlaying(false);
            _toast.Show("Can't play " + Path.GetFileName(path), longer: true);
            return;
        }
        _track.Looping = _looping;
        _track.Finished += OnFinished;
        _seek.Maximum = Math.Max(_track.Duration.TotalSeconds, 1);
        _seek.Value = 0;
        _total.Text = Time(_track.Duration);
        _track.Play();
        ShowPlaying(true);
    }

    private void ShowPlaying(bool playing)
    {
        _playing = playing;
        _play.Text = playing ? AlbumTile.PauseGlyph : AlbumTile.PlayGlyph;
    }

    private void TogglePlay()
    {
        if (_track == null) return;
        if (_playing)
        {
            _track.Pause();
            _resumeAfterInterruption = false; // an explicit pause - don't auto-resume
            ShowPlaying(false);
        }
        else
        {
            _track.Play();
            ShowPlaying(true);
        }
    }

    private void OnFinished()
    {
        ShowPlaying(false);
        if (_track == null) return;
        _seek.Value = _seek.Maximum;
        _elapsed.Text = Time(_track.Duration);
    }

    private void OnInterruptionBegan()
    {
        if (_track == null || !_playing) return;
        _track.Pause();
        ShowPlaying(false);
        _resumeAfterInterruption = true;
    }

    private void OnInterruptionEnded(bool shouldResume)
    {
        if (_resumeAfterInterruption && shouldResume && _track != null)
        {
            _track.Play();
            ShowPlaying(true);
        }
        _resumeAfterInterruption = false;
    }

    private void UpdatePosition()
    {
        if (_track == null || !_playing) return;
        var position = _track.Position < _track.Duration ? _track.Position : _track.Duration;
        _elapsed.Text = Time(position);
        if (!_seeking) _seek.Value = position.TotalSeconds;
    }

    private void UpdateLoopTint() => _loop.TextColor = _looping ? Palette.ElectricBlue : Palette.MediumFeldgrau;

    private void ReleaseTrack()
    {
        if (_track == null) return;
        _track.Finished -= OnFinished;
        _track.Dispose();
        _track = null;
    }

    private static string Time(TimeSpan t) => t.ToString(@"hh\:mm\:ss");
}
