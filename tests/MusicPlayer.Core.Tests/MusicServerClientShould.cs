using System.Net;
using System.Text;
using MusicPlayer.Core;

namespace MusicPlayer.Core.Tests;

public sealed class MusicServerClientShould
{
    private sealed class FakeSession : ISession
    {
        public string? Token { get; private set; } = "tok";
        public string? UserName { get; private set; } = "tester@example.com";
        public void Save(string token, string userName) { Token = token; UserName = userName; }
        public void Clear() { Token = null; UserName = null; }
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _answer;
        public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) { _answer = answer; }
        public List<HttpRequestMessage> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(_answer(request));
        }
    }

    private static (MusicServerClient, FakeHandler) Client(HttpStatusCode status, string body = "", byte[]? bytes = null)
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(status)
        {
            Content = bytes != null ? new ByteArrayContent(bytes) : new StringContent(body, Encoding.UTF8, "application/json"),
        });
        var http = new HttpClient(handler) { BaseAddress = MusicServerClient.BaseAddress };
        return (new MusicServerClient(http, new FakeSession()), handler);
    }

    [Fact]
    public async Task ReadTheMediaIndex_SignedInWithTheDeviceToken()
    {
        var (client, handler) = Client(HttpStatusCode.OK,
            """{"tracks":[{"artist":"Spot","album":null,"title":"Moon","dateAdded":"2026-01-01"},{"artist":"No Title"}]}""");

        var tracks = await client.FetchAllTracksAsync();

        var track = Assert.Single(tracks);
        Assert.Equal(new RemoteTrack("Spot", null, "Moon", "2026-01-01"), track);
        Assert.Equal("Bearer tok", handler.Requests[0].Headers.Authorization!.ToString());
        Assert.Equal("/api/sync/media-index", handler.Requests[0].RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task ThrowSignedOut_OnA401()
    {
        var (client, _) = Client(HttpStatusCode.Unauthorized);

        await Assert.ThrowsAsync<SignedOutException>(() => client.FetchAllTracksAsync());
    }

    [Fact]
    public async Task ReturnNoArt_OnA404()
    {
        var (client, handler) = Client(HttpStatusCode.NotFound);

        Assert.Null(await client.FetchArtAsync("Massive Attack", "Mezzanine", "Angel"));
        Assert.Equal("?artist=Massive%20Attack&album=Mezzanine&title=Angel", handler.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task SayWhichStatus_OnAnyOtherFailure()
    {
        var (client, _) = Client(HttpStatusCode.InternalServerError);

        var e = await Assert.ThrowsAsync<IOException>(() => client.FetchArtAsync("a", "b", "c"));
        Assert.Equal("Server returned 500 for cover art", e.Message);
    }

    [Fact]
    public async Task LeaveNoFile_WhenADownloadFails()
    {
        var (client, _) = Client(HttpStatusCode.InternalServerError);
        string dest = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "x.mp3");

        await Assert.ThrowsAsync<IOException>(() => client.DownloadTrackAsync(new RemoteTrack("a", "b", "c", null), dest));

        Assert.False(File.Exists(dest));
    }

    [Fact]
    public async Task SaveADownloadedTrack()
    {
        var (client, _) = Client(HttpStatusCode.OK, bytes: [1, 2, 3]);
        string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string dest = Path.Combine(folder, "Spot", "x.mp3");

        await client.DownloadTrackAsync(new RemoteTrack("a", "b", "c", null), dest);

        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(dest));
        Assert.False(File.Exists(dest + ".partial"));
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task RefuseAWrongPassword_WithAMessageForTheUser()
    {
        var (client, _) = Client(HttpStatusCode.Unauthorized);

        var e = await Assert.ThrowsAsync<SignedOutException>(() => client.LoginAsync("u", "wrong", "iPhone"));
        Assert.Equal("Invalid username or password.", e.Message);
    }

    [Fact]
    public async Task ReturnTheTokenAndUserName_OnSignIn()
    {
        var (client, handler) = Client(HttpStatusCode.OK, """{"token":"new","userName":"bryan"}""");

        var result = await client.LoginAsync("bryan", "pw", "Apple iPhone16,1 - Music Player 1.0.0");

        Assert.Equal(new SignInResult("new", "bryan"), result);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
    }
}
