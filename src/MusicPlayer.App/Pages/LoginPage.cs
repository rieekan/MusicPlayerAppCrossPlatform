using MusicPlayer.Core;

namespace MusicPlayer.App.Pages;

// Signs this phone in to MusicAdmin with the User's own username and password. Shown whenever
// there's no device token - first run, after Sign out, or after the token is revoked on the
// admin Users page.
public sealed class LoginPage : ContentPage
{
    private readonly IMusicServer _server;
    private readonly ISession _session;
    private readonly Navigator _navigator;
    private readonly Entry _userName;
    private readonly Entry _password;
    private readonly Label _error;
    private readonly Button _signIn;

    public LoginPage(IMusicServer server, ISession session, Navigator navigator, string? lastUserName)
    {
        _server = server;
        _session = session;
        _navigator = navigator;

        Title = "Music App";
        BackgroundColor = Palette.Black;

        _userName = new Entry
        {
            Placeholder = "Username",
            Text = lastUserName,
            Keyboard = Keyboard.Email,
            IsSpellCheckEnabled = false,
            IsTextPredictionEnabled = false,
            ReturnType = ReturnType.Next,
            TextColor = Palette.White,
            PlaceholderColor = Palette.MediumFeldgrau,
        };
        _password = new Entry
        {
            Placeholder = "Password",
            IsPassword = true,
            ReturnType = ReturnType.Done,
            TextColor = Palette.White,
            PlaceholderColor = Palette.MediumFeldgrau,
        };
        _error = new Label { TextColor = Color.FromArgb("#FFFF6B6B"), IsVisible = false };
        _signIn = new Button { Text = "Sign in", BackgroundColor = Palette.Feldgrau, TextColor = Palette.White };

        _userName.Completed += (_, _) => _password.Focus();
        _password.Completed += (_, _) => SignIn();
        _signIn.Clicked += (_, _) => SignIn();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(24, 48),
                Spacing = 16,
                Children =
                {
                    new Label { Text = "Sign in to MusicAdmin", FontSize = 20, TextColor = Palette.White },
                    _userName,
                    _password,
                    _error,
                    _signIn,
                },
            },
        };
    }

    private async void SignIn()
    {
        string userName = (_userName.Text ?? "").Trim();
        string password = _password.Text ?? "";
        if (userName.Length == 0 || password.Length == 0)
        {
            ShowError("Username and password are both required.");
            return;
        }

        _signIn.IsEnabled = false;
        _signIn.Text = "Signing in...";
        _error.IsVisible = false;

        string deviceName = DeviceInfo.Current.Manufacturer + " " + DeviceInfo.Current.Model + " - Music Player " + AppInfo.Current.VersionString;
        try
        {
            var result = await _server.LoginAsync(userName, password, deviceName);
            _session.Save(result.Token, result.UserName);
            _navigator.ShowAlbums();
        }
        catch (SignedOutException e)
        {
            ShowError(e.Message);
        }
        catch (Exception e)
        {
            ShowError("Couldn't reach MusicAdmin (" + e.Message + "). Check your connection and try again.");
        }
    }

    private void ShowError(string message)
    {
        _error.Text = message;
        _error.IsVisible = true;
        _signIn.IsEnabled = true;
        _signIn.Text = "Sign in";
    }
}
