using System.Collections.ObjectModel;
using Microsoft.Maui.Controls.Shapes;
using MusicPlayer.Core;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.App.Pages;

// The album grid (the Android app's MainActivity2). Each time it's shown - first open,
// coming back from an album or New Music, the app returning from the background, or a pull
// down - it rescans the phone's music off the UI thread, then asks MusicAdmin for new music
// and for cover art the albums lack. A failed check says why in a short message.
public sealed class AlbumsPage : ContentPage
{
    private const double GridPadding = 12;
    private const double TilePadding = 8;

    private readonly IMusicServer _server;
    private readonly ILocalLibrary _library;
    private readonly IAlbumArtStore _artStore;
    private readonly NewMusicFinder _newMusic;
    private readonly AlbumPlayer _albumPlayer;
    private readonly Navigator _navigator;

    private readonly ObservableCollection<AlbumTile> _tiles = new();
    private readonly RefreshView _refresh;
    private readonly Grid _banner;
    private readonly Label _bannerText;
    private readonly ToastPresenter _toast;

    private List<Album>? _albums;
    private List<RemoteTrack> _newTracks = new();
    private double _artSize = 150;
    private bool _scanning;
    private bool _fetchingArt;
    private Window? _resumeWindow;

    public AlbumsPage(ISession session, IMusicServer server, ILocalLibrary library, IAlbumArtStore artStore,
        NewMusicFinder newMusic, AlbumPlayer albumPlayer, Navigator navigator)
    {
        _server = server;
        _library = library;
        _artStore = artStore;
        _newMusic = newMusic;
        _albumPlayer = albumPlayer;
        _navigator = navigator;

        Title = "Music App v" + AppInfo.Current.VersionString + " (" + AppInfo.Current.BuildString + ") - " + session.UserName;
        BackgroundColor = Palette.Black;
        ToolbarItems.Add(new ToolbarItem("Sign out", null, SignOut));

        _bannerText = new Label { TextColor = Palette.White, FontSize = 14, Padding = 14, VerticalOptions = LayoutOptions.Center };
        var openNewMusic = new TapGestureRecognizer();
        openNewMusic.Tapped += async (_, _) => await _navigator.ShowNewMusicAsync(Navigation, _newTracks);
        _bannerText.GestureRecognizers.Add(openNewMusic);
        var dismiss = new Label { Text = "✕", TextColor = Palette.White, FontSize = 16, Padding = 14, VerticalOptions = LayoutOptions.Center };
        var dismissTap = new TapGestureRecognizer();
        dismissTap.Tapped += (_, _) => _banner!.IsVisible = false;
        dismiss.GestureRecognizers.Add(dismissTap);
        _banner = new Grid
        {
            BackgroundColor = Palette.Feldgrau,
            IsVisible = false,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
        };
        _banner.Add(_bannerText, 0);
        _banner.Add(dismiss, 1);

        var grid = new CollectionView
        {
            ItemsSource = _tiles,
            ItemsLayout = new GridItemsLayout(2, ItemsLayoutOrientation.Vertical) { VerticalItemSpacing = GridPadding, HorizontalItemSpacing = GridPadding },
            Margin = new Thickness(GridPadding),
            ItemTemplate = new DataTemplate(BuildTile),
            EmptyView = new Label
            {
                Text = "No music on this phone yet. Copy MP3s in with the Files app (On My iPhone > Music Player), or download new music when the banner offers it. Pull down to look again.",
                TextColor = Palette.MediumFeldgrau,
                Padding = 24,
                HorizontalTextAlignment = TextAlignment.Center,
            },
        };
        _refresh = new RefreshView { Content = grid, RefreshColor = Palette.White };
        _refresh.Command = new Command(async () => await RefreshAsync());

        var root = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        root.Add(_banner, 0, 0);
        root.Add(_refresh, 0, 1);
        Content = root;
        _toast = new ToastPresenter(root);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _albumPlayer.Changed += UpdatePlayButtons;
        UpdatePlayButtons();
        if (_resumeWindow == null && Window != null)
        {
            _resumeWindow = Window;
            _resumeWindow.Resumed += OnAppResumed;
        }
        _ = RefreshAsync();
    }

    protected override void OnDisappearing()
    {
        _albumPlayer.Changed -= UpdatePlayButtons;
        base.OnDisappearing();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0) return;
        _artSize = (width - GridPadding * 3) / 2 - TilePadding * 2;
        foreach (var tile in _tiles) tile.ArtSize = _artSize;
    }

    // The app came back from the background. Only the page on top rescans; a page that was
    // replaced (signed out) unhooks itself.
    private void OnAppResumed(object? sender, EventArgs e)
    {
        if (Window == null)
        {
            _resumeWindow!.Resumed -= OnAppResumed;
            _resumeWindow = null;
            return;
        }
        if (Navigation.NavigationStack.LastOrDefault() == this) _ = RefreshAsync();
    }

    private View BuildTile()
    {
        var art = new Image { Aspect = Aspect.AspectFill, BackgroundColor = Palette.Black };
        art.SetBinding(Image.SourceProperty, static (AlbumTile t) => t.Art);
        art.SetBinding(HeightRequestProperty, static (AlbumTile t) => t.ArtSize);

        var play = new Button
        {
            WidthRequest = 56,
            HeightRequest = 56,
            CornerRadius = 28,
            Padding = 0,
            FontSize = 22,
            BackgroundColor = Color.FromArgb("#80000000"),
            TextColor = Palette.White,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        play.SetBinding(Button.TextProperty, static (AlbumTile t) => t.Button);
        play.Clicked += (s, _) =>
        {
            if (((Button)s!).BindingContext is AlbumTile t) OnAlbumPlayClicked(t);
        };

        var name = new Label { TextColor = Palette.White, FontSize = 15, FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.TailTruncation, Margin = new Thickness(0, 8, 0, 0) };
        name.SetBinding(Label.TextProperty, static (AlbumTile t) => t.Name);
        var artist = new Label { TextColor = Palette.MediumFeldgrau, FontSize = 13, LineBreakMode = LineBreakMode.TailTruncation, Margin = new Thickness(0, 0, 0, 4) };
        artist.SetBinding(Label.TextProperty, static (AlbumTile t) => t.Artist);

        var tile = new Border
        {
            BackgroundColor = Palette.DarkFeldgrau,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Padding = TilePadding,
            Content = new VerticalStackLayout { Children = { new Grid { Children = { art, play } }, name, artist } },
        };
        var open = new TapGestureRecognizer();
        open.Tapped += async (_, _) =>
        {
            if (tile.BindingContext is AlbumTile t) await _navigator.ShowTrackListAsync(Navigation, t.Album);
        };
        tile.GestureRecognizers.Add(open);
        return tile;
    }

    private async Task RefreshAsync()
    {
        if (_scanning)
        {
            _refresh.IsRefreshing = false;
            return;
        }
        _scanning = true;
        try
        {
            var scanned = await Task.Run(_library.Scan);
            ShowAlbums(scanned);
        }
        catch (Exception e)
        {
            _toast.Show("Couldn't read the music on this phone: " + e.Message, longer: true);
        }
        finally
        {
            _scanning = false;
            _refresh.IsRefreshing = false;
        }
        if (_albums == null) return;
        await Task.WhenAll(CheckForNewMusicAsync(), FetchMissingArtAsync());
    }

    private void ShowAlbums(List<Album> scanned)
    {
        _albums = scanned;
        for (int i = 0; i < scanned.Count; i++)
        {
            if (i >= _tiles.Count) _tiles.Add(new AlbumTile(scanned[i], _artSize));
            else if (_tiles[i].Album.Key == scanned[i].Key) _tiles[i].Album = scanned[i];
            else _tiles[i] = new AlbumTile(scanned[i], _artSize);
        }
        while (_tiles.Count > scanned.Count) _tiles.RemoveAt(_tiles.Count - 1);
        UpdatePlayButtons();
    }

    // Same album: Pause while playing, resume where it paused otherwise. A different album
    // replaces whatever was playing and starts at track 1.
    private void OnAlbumPlayClicked(AlbumTile tile)
    {
        if (tile.Album.Key == _albumPlayer.AlbumKey && _albumPlayer.State != PlaybackState.Idle)
        {
            _albumPlayer.Toggle();
            return;
        }
        _albumPlayer.PlayAlbum(tile.Album);
    }

    private void UpdatePlayButtons()
    {
        foreach (var tile in _tiles)
        {
            bool playing = _albumPlayer.State == PlaybackState.Playing && _albumPlayer.AlbumKey == tile.Album.Key;
            tile.Button = playing ? AlbumTile.PauseGlyph : AlbumTile.PlayGlyph;
        }
    }

    // The server's whole index, diffed against the phone's tracks; anything not here is
    // offered in the banner, newest first.
    private async Task CheckForNewMusicAsync()
    {
        var albums = _albums!;
        try
        {
            var remote = await _server.FetchAllTracksAsync();
            _newTracks = _newMusic.Find(albums, remote);
            _bannerText.Text = "Download new music? (" + _newTracks.Count + ")";
            _banner.IsVisible = _newTracks.Count > 0;
        }
        catch (SignedOutException)
        {
            _navigator.ReturnToSignIn();
        }
        catch (Exception e)
        {
            _toast.Show("Couldn't check for new music: " + e.Message, longer: true);
        }
    }

    // Asks MusicAdmin, one album at a time, for the art of each album that still has none (and
    // that the server didn't recently say it lacks); each answer is stored on the phone and its
    // tile redrawn. Failures are counted and reported once.
    private async Task FetchMissingArtAsync()
    {
        if (_fetchingArt || _albums == null) return;
        var missing = _albums
            .Where(a => a.CoverArt == null && a.TrackTitles.Count > 0 && a.Artist != "Unknown Artist" && !_artStore.RecentlyMissing(a))
            .ToList();
        if (missing.Count == 0) return;

        _fetchingArt = true;
        int failures = 0;
        string? lastReason = null;
        try
        {
            foreach (var album in missing)
            {
                try
                {
                    byte[]? art = await _server.FetchArtAsync(album.Artist, album.Name, album.TrackTitles[0]);
                    if (art == null)
                    {
                        _artStore.MarkMissing(album);
                        continue;
                    }
                    _artStore.Save(album, art);
                    album.CoverArt = art;
                    foreach (var tile in _tiles.Where(t => t.Album.Key == album.Key))
                    {
                        tile.Album.CoverArt = art;
                        tile.RefreshArt();
                    }
                }
                catch (SignedOutException)
                {
                    _navigator.ReturnToSignIn();
                    return;
                }
                catch (Exception e)
                {
                    failures++;
                    lastReason = e.Message;
                }
            }
        }
        finally
        {
            _fetchingArt = false;
        }
        if (failures > 0)
            _toast.Show("Couldn't load cover art for " + failures + (failures == 1 ? " album: " : " albums: ") + lastReason, longer: true);
    }

    // Revokes this phone's token on the server (best effort - with no network it still signs
    // out on the phone), then back to the sign-in page.
    private async void SignOut()
    {
        try
        {
            await _server.LogoutAsync();
        }
        catch (Exception)
        {
            // Signed out on the phone regardless; the token can also be revoked on the admin Users page.
        }
        _navigator.ReturnToSignIn();
    }
}
