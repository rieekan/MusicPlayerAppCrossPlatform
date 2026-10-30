namespace MusicPlayer.Core;

// Who is signed in to MusicAdmin on this phone. The device token from api/app/login is sent
// as "Authorization: Bearer <token>" on every MusicAdmin call.
public interface ISession
{
    string? Token { get; }
    string? UserName { get; }
    bool IsSignedIn => Token != null;
    void Save(string token, string userName);
    void Clear();
}
