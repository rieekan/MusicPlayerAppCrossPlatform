using MusicPlayer.Core;

namespace MusicPlayer.App;

// The device token and User name in the iPhone Keychain (SecureStorage) - private to this app
// and encrypted at rest. Read once, then kept in memory. SecureStorage's iOS implementation
// completes synchronously, so waiting on it here doesn't block.
public sealed class SecureSession : ISession
{
    private const string TokenKey = "token";
    private const string UserNameKey = "userName";

    private bool _loaded;
    private string? _token;
    private string? _userName;

    public string? Token
    {
        get
        {
            Load();
            return _token;
        }
    }

    public string? UserName
    {
        get
        {
            Load();
            return _userName;
        }
    }

    public void Save(string token, string userName)
    {
        SecureStorage.Default.SetAsync(TokenKey, token).GetAwaiter().GetResult();
        SecureStorage.Default.SetAsync(UserNameKey, userName).GetAwaiter().GetResult();
        _token = token;
        _userName = userName;
        _loaded = true;
    }

    public void Clear()
    {
        SecureStorage.Default.RemoveAll();
        _token = null;
        _userName = null;
        _loaded = true;
    }

    private void Load()
    {
        if (_loaded) return;
        _token = SecureStorage.Default.GetAsync(TokenKey).GetAwaiter().GetResult();
        _userName = SecureStorage.Default.GetAsync(UserNameKey).GetAwaiter().GetResult();
        _loaded = true;
    }
}
