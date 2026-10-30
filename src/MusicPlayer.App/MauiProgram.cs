using MusicPlayer.Core;
using MusicPlayer.Core.Playback;

namespace MusicPlayer.App;

public class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // The app's Documents folder: MP3s copied in through the Files app, and downloads.
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        var services = builder.Services;
        services.AddSingleton<ISession, SecureSession>();
        services.AddSingleton(new HttpClient { BaseAddress = MusicServerClient.BaseAddress, Timeout = TimeSpan.FromSeconds(30) });
        services.AddSingleton<IMusicServer, MusicServerClient>();
        services.AddSingleton<IAlbumArtStore>(new AlbumArtStore(Path.Combine(FileSystem.AppDataDirectory, "album-art"), TimeProvider.System));
        services.AddSingleton<ITrackTagReader, TagLibTagReader>();
        services.AddSingleton<ILocalLibrary>(sp => new LocalLibrary([documents], sp.GetRequiredService<ITrackTagReader>(), sp.GetRequiredService<IAlbumArtStore>()));
        services.AddSingleton(new DownloadLocation(documents));
        services.AddSingleton<NewMusicFinder>();
        services.AddSingleton<IAudioEngine, IosAudioEngine>();
        services.AddSingleton<AlbumPlayer>();
        services.AddSingleton<LockScreenControls>();
        services.AddSingleton<Navigator>();

        return builder.Build();
    }
}
