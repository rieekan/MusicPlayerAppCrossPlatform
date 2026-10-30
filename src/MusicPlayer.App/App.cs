namespace MusicPlayer.App;

public class App : Application
{
    private readonly Navigator _navigator;

    // LockScreenControls is taken here only so it exists (and listens to the album player)
    // from the start.
    public App(Navigator navigator, LockScreenControls lockScreen)
    {
        _navigator = navigator;
        UserAppTheme = AppTheme.Dark;
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(_navigator.StartPage());
}
