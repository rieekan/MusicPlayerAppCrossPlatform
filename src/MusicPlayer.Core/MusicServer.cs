using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MusicPlayer.Core;

public sealed record SignInResult(string Token, string UserName);

// MusicAdmin's endpoints for the Music Player (SyncController.cs and AppAuthController.cs).
// Every call but LoginAsync is signed in with the phone's device token; a 401 throws
// SignedOutException. Any other failure throws with the server's status.
public interface IMusicServer
{
    Task<List<RemoteTrack>> FetchAllTracksAsync(CancellationToken ct = default);

    // Streams the track's MP3 to destPath (folders created). A failed download leaves no
    // file behind, so a half-written MP3 never looks downloaded.
    Task DownloadTrackAsync(RemoteTrack track, string destPath, CancellationToken ct = default);

    // MusicAdmin's cover art for an album with none of its own: the track by artist + title,
    // else any track by artist on album. Null when the server has none (404).
    Task<byte[]?> FetchArtAsync(string artist, string album, string title, CancellationToken ct = default);

    // Throws SignedOutException ("Invalid username or password.") on a wrong username or password.
    Task<SignInResult> LoginAsync(string userName, string password, string deviceName, CancellationToken ct = default);

    // Revokes this phone's token on the server.
    Task LogoutAsync(CancellationToken ct = default);
}

public sealed class MusicServerClient : IMusicServer
{
    public static readonly Uri BaseAddress = new("https://music.bryanlloydpayneconsulting.com/");

    private readonly HttpClient _http;
    private readonly ISession _session;

    // http.BaseAddress must be set (BaseAddress above in the app).
    public MusicServerClient(HttpClient http, ISession session)
    {
        _http = http;
        _session = session;
    }

    public async Task<List<RemoteTrack>> FetchAllTracksAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, "api/sync/media-index", ct);
        EnsureOk(response, "the music list");

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var tracks = new List<RemoteTrack>();
        foreach (var t in json.RootElement.GetProperty("tracks").EnumerateArray())
        {
            string? artist = Text(t, "artist");
            string? title = Text(t, "title");
            if (artist == null || title == null) continue;
            tracks.Add(new RemoteTrack(artist, Text(t, "album"), title, Text(t, "dateAdded")));
        }
        return tracks;
    }

    public async Task DownloadTrackAsync(RemoteTrack track, string destPath, CancellationToken ct = default)
    {
        string url = "api/sync/download?artist=" + Uri.EscapeDataString(track.Artist) + "&title=" + Uri.EscapeDataString(track.Title);
        using var response = await SendAsync(HttpMethod.Get, url, ct, HttpCompletionOption.ResponseHeadersRead);
        EnsureOk(response, "\"" + track.Title + "\"");

        Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
        string partial = destPath + ".partial";
        try
        {
            await using (var output = File.Create(partial))
            {
                await response.Content.CopyToAsync(output, ct);
            }
            File.Move(partial, destPath, overwrite: true);
        }
        catch
        {
            File.Delete(partial);
            throw;
        }
    }

    public async Task<byte[]?> FetchArtAsync(string artist, string album, string title, CancellationToken ct = default)
    {
        string url = "api/sync/art?artist=" + Uri.EscapeDataString(artist)
            + "&album=" + Uri.EscapeDataString(album)
            + "&title=" + Uri.EscapeDataString(title);
        using var response = await SendAsync(HttpMethod.Get, url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        EnsureOk(response, "cover art");
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task<SignInResult> LoginAsync(string userName, string password, string deviceName, CancellationToken ct = default)
    {
        var body = new JsonObject { ["userName"] = userName, ["password"] = password, ["deviceName"] = deviceName };
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/app/login")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        using var response = await _http.SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            throw new SignedOutException("Invalid username or password.");
        if (response.StatusCode != HttpStatusCode.OK)
            throw new IOException("Server returned " + (int)response.StatusCode + " for sign-in");

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return new SignInResult(json.RootElement.GetProperty("token").GetString()!, json.RootElement.GetProperty("userName").GetString()!);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Post, "api/app/logout", ct);
        EnsureOk(response, "sign-out");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, CancellationToken ct,
        HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        using var request = new HttpRequestMessage(method, url);
        if (_session.Token != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.Token);
        if (method == HttpMethod.Post)
            request.Content = new ByteArrayContent([]);
        return await _http.SendAsync(request, completion, ct);
    }

    private static void EnsureOk(HttpResponseMessage response, string what)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new SignedOutException("Signed out of MusicAdmin.");
        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw new IOException("Server returned " + (int)response.StatusCode + " for " + what);
        }
    }

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
