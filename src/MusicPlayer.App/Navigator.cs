using MusicPlayer.App.Pages;
using MusicPlayer.Core;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.App;

// Builds each page with what it needs and moves between them. Signing in replaces the whole
// page stack, and so does being signed out (Sign out, or a 401 from MusicAdmin when the token
// was revoked on the admin Users page).
public sealed class Navigator
{
    private readonly ISession _session;
    private readonly IMusicServer _server;
    private readonly ILocalLibrary _library;
    private readonly IAlbumArtStore _artStore;
    private readonly NewMusicFinder _newMusic;
    private readonly DownloadLocation _downloads;
    private readonly AlbumPlayer _albumPlayer;
    private readonly IAudioEngine _engine;

    public Navigator(ISession session, IMusicServer server, ILocalLibrary library, IAlbumArtStore artStore,
        NewMusicFinder newMusic, DownloadLocation downloads, AlbumPlayer albumPlayer, IAudioEngine engine)
    {
        _session = session;
        _server = server;
        _library = library;
        _artStore = artStore;
        _newMusic = newMusic;
        _downloads = downloads;
        _albumPlayer = albumPlayer;
        _engine = engine;
    }

    public Page StartPage() => Wrap(_session.IsSignedIn ? Albums() : SignIn(null));

    public void ShowAlbums() => SetRoot(Albums());

    // The device token is gone - clear it and sign in again, with the User name filled in.
    public void ReturnToSignIn()
    {
        string? userName = _session.UserName;
        _session.Clear();
        SetRoot(SignIn(userName));
    }

    public Task ShowTrackListAsync(INavigation nav, Album album) =>
        nav.PushAsync(new TrackListPage(album, _albumPlayer, this));

    public Task ShowNewMusicAsync(INavigation nav, List<RemoteTrack> tracks) =>
        nav.PushAsync(new NewMusicPage(tracks, _server, _downloads, this));

    public Task ShowPlayerAsync(INavigation nav, Album album, int index) =>
        nav.PushAsync(new PlayerPage(album, index, _albumPlayer, _engine));

    private AlbumsPage Albums() => new(_session, _server, _library, _artStore, _newMusic, _albumPlayer, this);

    private LoginPage SignIn(string? userName) => new(_server, _session, this, userName);

    private static NavigationPage Wrap(Page page) => new(page)
    {
        BarBackgroundColor = Palette.DarkFeldgrau,
        BarTextColor = Palette.White,
    };

    private static void SetRoot(Page page) => Application.Current!.Windows[0].Page = Wrap(page);
}
