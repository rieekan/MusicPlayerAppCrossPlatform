using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MusicPlayer.Core;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.App.Pages;

// The Album Track List (the Android app's TrackSelectionActivity). A tap on a track plays the
// album from that track. The now-playing bar at the bottom has Previous / Play-Pause / Next for
// this album, and the current track's row shows a Play/Pause button in electric blue. Tapping
// the bar's title opens the single-track player on the current track.
public sealed class TrackListPage : ContentPage
{
    private readonly Album _album;
    private readonly AlbumPlayer _player;
    private readonly Navigator _navigator;
    private readonly ObservableCollection<TrackRow> _rows;
    private readonly Label _nowPlaying;
    private readonly ProgressBar _progress;
    private readonly Button _previous;
    private readonly Button _playPause;
    private readonly Button _next;
    private IDispatcherTimer? _progressTimer;

    public TrackListPage(Album album, AlbumPlayer player, Navigator navigator)
    {
        _album = album;
        _player = player;
        _navigator = navigator;

        Title = album.Name;
        BackgroundColor = Palette.Black;
        _rows = new ObservableCollection<TrackRow>(album.TrackTitles.Select((t, i) => new TrackRow(i, t)));

        var list = new CollectionView { ItemsSource = _rows, ItemTemplate = new DataTemplate(BuildRow), SelectionMode = SelectionMode.None };

        _nowPlaying = new Label { TextColor = Palette.White, FontSize = 15, LineBreakMode = LineBreakMode.TailTruncation, VerticalOptions = LayoutOptions.Center };
        var openPlayer = new TapGestureRecognizer();
        openPlayer.Tapped += async (_, _) => await OpenPlayerOnCurrentTrackAsync();
        _nowPlaying.GestureRecognizers.Add(openPlayer);
        _progress = new ProgressBar { ProgressColor = Palette.ElectricBlue };
        _previous = BarButton("⏮︎");
        _playPause = BarButton(AlbumTile.PlayGlyph);
        _next = BarButton("⏭︎");
        _previous.Clicked += (_, _) => { if (IsThisAlbumPlaying) _player.Previous(); };
        _next.Clicked += (_, _) => { if (IsThisAlbumPlaying) _player.Next(); };
        _playPause.Clicked += (_, _) =>
        {
            if (IsThisAlbumPlaying) _player.Toggle();
            else _player.PlayAlbumFrom(_album, 0);
        };

        var bar = new Grid
        {
            BackgroundColor = Palette.DarkestFeldgrau,
            Padding = new Thickness(12, 8),
            ColumnSpacing = 4,
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto) },
        };
        bar.Add(_progress, 0, 0);
        Grid.SetColumnSpan(_progress, 4);
        bar.Add(_nowPlaying, 0, 1);
        bar.Add(_previous, 1, 1);
        bar.Add(_playPause, 2, 1);
        bar.Add(_next, 3, 1);

        var root = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) } };
        root.Add(new Label { Text = album.Artist, TextColor = Palette.MediumFeldgrau, FontSize = 14, Padding = new Thickness(16, 8) }, 0, 0);
        root.Add(list, 0, 1);
        root.Add(bar, 0, 2);
        Content = root;
    }

    private bool IsThisAlbumPlaying => _player.IsPlayingAlbum(_album.Key);

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _player.Changed += RefreshPlayback;
        _progressTimer = Dispatcher.CreateTimer();
        _progressTimer.Interval = TimeSpan.FromMilliseconds(500);
        _progressTimer.Tick += (_, _) => UpdateProgress();
        _progressTimer.Start();
        RefreshPlayback();
    }

    protected override void OnDisappearing()
    {
        _progressTimer?.Stop();
        _player.Changed -= RefreshPlayback;
        base.OnDisappearing();
    }

    private static Button BarButton(string glyph) => new()
    {
        Text = glyph,
        FontSize = 22,
        WidthRequest = 48,
        HeightRequest = 48,
        Padding = 0,
        BackgroundColor = Colors.Transparent,
        TextColor = Palette.White,
    };

    private View BuildRow()
    {
        var logo = new Image { Source = "album_default.png", WidthRequest = 40, HeightRequest = 40 };
        logo.SetBinding(IsVisibleProperty, static (TrackRow r) => r.IsOther);
        var toggle = new Button { WidthRequest = 40, HeightRequest = 40, Padding = 0, FontSize = 18, BackgroundColor = Colors.Transparent, TextColor = Palette.ElectricBlue };
        toggle.SetBinding(Button.TextProperty, static (TrackRow r) => r.Glyph);
        toggle.SetBinding(IsVisibleProperty, static (TrackRow r) => r.IsCurrent);
        toggle.Clicked += (_, _) => _player.Toggle();

        var title = new Label { FontSize = 16, LineBreakMode = LineBreakMode.TailTruncation, VerticalOptions = LayoutOptions.Center };
        title.SetBinding(Label.TextProperty, static (TrackRow r) => r.Title);
        title.SetBinding(Label.TextColorProperty, static (TrackRow r) => r.TitleColor);

        var row = new Grid
        {
            Padding = new Thickness(12, 6),
            ColumnSpacing = 12,
            ColumnDefinitions = { new ColumnDefinition(44), new ColumnDefinition(GridLength.Star) },
        };
        row.Add(new Grid { Children = { logo, toggle } }, 0);
        row.Add(title, 1);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (row.BindingContext is TrackRow r) _player.PlayAlbumFrom(_album, r.Index);
        };
        row.GestureRecognizers.Add(tap);
        return row;
    }

    private async Task OpenPlayerOnCurrentTrackAsync()
    {
        if (!IsThisAlbumPlaying) return;
        int index = _player.CurrentIndex;
        if (index < 0 || index >= _album.TrackPaths.Count) return;
        // The single-track player pauses the album itself.
        await _navigator.ShowPlayerAsync(Navigation, _album, index);
    }

    private void RefreshPlayback()
    {
        bool mine = IsThisAlbumPlaying;
        bool playing = mine && _player.State == PlaybackState.Playing;
        foreach (var row in _rows)
        {
            row.Show(mine && _player.CurrentIndex == row.Index, playing);
        }
        _nowPlaying.Text = mine ? _player.CurrentTitle : "Play album";
        _playPause.Text = playing ? AlbumTile.PauseGlyph : AlbumTile.PlayGlyph;
        _previous.IsEnabled = mine;
        _next.IsEnabled = mine;
        _previous.Opacity = mine ? 1 : 0.4;
        _next.Opacity = mine ? 1 : 0.4;
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        double duration = IsThisAlbumPlaying ? _player.Duration.TotalMilliseconds : 0;
        _progress.Progress = duration > 0 ? Math.Min(_player.Position.TotalMilliseconds / duration, 1) : 0;
    }

    internal sealed class TrackRow : INotifyPropertyChanged
    {
        private bool _current;
        private bool _playing;

        public TrackRow(int index, string title)
        {
            Index = index;
            Title = title;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public int Index { get; }
        public string Title { get; }
        public bool IsCurrent => _current;
        public bool IsOther => !_current;
        public string Glyph => _playing ? AlbumTile.PauseGlyph : AlbumTile.PlayGlyph;
        // Electric blue marks the current track - the same "ON" color as Loop.
        public Color TitleColor => _current ? Palette.ElectricBlue : Palette.White;

        public void Show(bool current, bool playing)
        {
            if (_current == current && _playing == playing) return;
            _current = current;
            _playing = playing;
            Raise(nameof(IsCurrent));
            Raise(nameof(IsOther));
            Raise(nameof(Glyph));
            Raise(nameof(TitleColor));
        }

        private void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
