using System.ComponentModel;
using System.Runtime.CompilerServices;
using MusicPlayer.Core;

namespace MusicPlayer.App.Pages;

// The tracks the album grid's "Download new music?" banner found on the server but not on the
// phone, newest first, one download button per row (the Android app's NewMusicActivity).
// Downloads land in the app's Documents folder as Artist/Album/Title.mp3, where the next
// rescan finds them.
public sealed class NewMusicPage : ContentPage
{
    private const string DownloadGlyph = "⬇︎";
    private const string DoneGlyph = "✓";

    private readonly IMusicServer _server;
    private readonly DownloadLocation _downloads;
    private readonly Navigator _navigator;
    private readonly ToastPresenter _toast;

    public NewMusicPage(List<RemoteTrack> tracks, IMusicServer server, DownloadLocation downloads, Navigator navigator)
    {
        _server = server;
        _downloads = downloads;
        _navigator = navigator;

        Title = "New Music";
        BackgroundColor = Palette.Black;

        var list = new CollectionView
        {
            ItemsSource = tracks.Select(t => new NewTrackRow(t)).ToList(),
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.None,
        };
        var root = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
        root.Add(new Label { Text = tracks.Count + " track(s)", TextColor = Palette.MediumFeldgrau, FontSize = 14, Padding = new Thickness(16, 8) }, 0, 0);
        root.Add(list, 0, 1);
        Content = root;
        _toast = new ToastPresenter(root);
    }

    private View BuildRow()
    {
        var title = new Label { TextColor = Palette.White, FontSize = 16, LineBreakMode = LineBreakMode.TailTruncation };
        title.SetBinding(Label.TextProperty, static (NewTrackRow r) => r.Track.Title);
        var artistAlbum = new Label { TextColor = Palette.MediumFeldgrau, FontSize = 13, LineBreakMode = LineBreakMode.TailTruncation };
        artistAlbum.SetBinding(Label.TextProperty, static (NewTrackRow r) => r.ArtistAlbum);

        var download = new Button { WidthRequest = 48, HeightRequest = 48, Padding = 0, FontSize = 22, BackgroundColor = Colors.Transparent, TextColor = Palette.White };
        download.SetBinding(Button.TextProperty, static (NewTrackRow r) => r.Glyph);
        download.SetBinding(IsEnabledProperty, static (NewTrackRow r) => r.CanDownload);
        download.Clicked += async (s, _) =>
        {
            if (((Button)s!).BindingContext is NewTrackRow r) await DownloadAsync(r);
        };

        var row = new Grid
        {
            Padding = new Thickness(16, 8),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
        };
        row.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { title, artistAlbum } }, 0);
        row.Add(download, 1);
        return row;
    }

    private async Task DownloadAsync(NewTrackRow row)
    {
        if (!row.CanDownload) return;
        row.SetState(downloading: true, done: false);
        try
        {
            await _server.DownloadTrackAsync(row.Track, _downloads.PathFor(row.Track));
            row.SetState(downloading: false, done: true);
            _toast.Show("Downloaded \"" + row.Track.Title + "\"");
        }
        catch (SignedOutException)
        {
            _navigator.ReturnToSignIn();
        }
        catch (Exception e)
        {
            row.SetState(downloading: false, done: false);
            _toast.Show("Download failed: " + e.Message, longer: true);
        }
    }

    internal sealed class NewTrackRow : INotifyPropertyChanged
    {
        private bool _downloading;
        private bool _done;

        public NewTrackRow(RemoteTrack track)
        {
            Track = track;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public RemoteTrack Track { get; }
        public string ArtistAlbum => Track.Artist + " - " + Track.AlbumOrDefault;
        public string Glyph => _done ? DoneGlyph : DownloadGlyph;
        public bool CanDownload => !_downloading && !_done;

        public void SetState(bool downloading, bool done)
        {
            _downloading = downloading;
            _done = done;
            Raise(nameof(Glyph));
            Raise(nameof(CanDownload));
        }

        private void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
