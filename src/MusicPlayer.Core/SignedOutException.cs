namespace MusicPlayer.Core;

// MusicAdmin answered 401: this phone's device token is missing or was revoked (Sign out,
// or the admin Users page's Revoke). The caller clears the session and shows the sign-in page.
public class SignedOutException : IOException
{
    public SignedOutException(string message) : base(message)
    {
    }
}
