using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

public class LrclibLyricsSourceServiceTest
{
    private readonly ConfigLyricsSource _config = new();
    private readonly StubHandler _handler = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private LrclibLyricsSourceService Service()
    {
        return new(new(_handler), Options.Create(_config), NullLogger<LrclibLyricsSourceService>.Instance);
    }

    private static string Track(string title, string? plain, string? synced, bool instrumental = false, int duration = 200, string artist = "Artist", string? album = "Album")
    {
        return $$"""{"id":1,"trackName":{{Json(title)}},"artistName":{{Json(artist)}},"albumName":{{Json(album)}},"duration":{{duration}},"instrumental":{{(instrumental ? "true" : "false")}},"plainLyrics":{{Json(plain)}},"syncedLyrics":{{Json(synced)}}}""";
    }

    private static string Json(string? value) => value is null ? "null" : JsonSerializer.Serialize(value);

    private static string Tracks(params string[] trackList) => $"[{string.Join(',', trackList)}]";

    [Fact]
    public async Task SyncedText_IsPreferredOverPlain_AndSyncedCandidatesComeFirst()
    {
        _handler.Body = Tracks(Track("Plain only", "plain words", null), Track("Both", "plain words", "[00:01.00]synced words"));

        List<ResponseLyricsLookup>? result = await Service().Search("Song", "Artist", null, Token);

        Assert.NotNull(result);
        Assert.Equal(["Both", "Plain only"], result.Select(x => x.Title));
        Assert.True(result[0].IsTimed);
        Assert.Equal("[00:01.00]synced words", result[0].Text);
        Assert.False(result[1].IsTimed);
        Assert.Equal("plain words", result[1].Text);
    }

    [Fact]
    public async Task Instrumentals_AndCandidatesWithoutText_AreLeftOut()
    {
        _handler.Body = Tracks(Track("Instrumental", null, null, instrumental: true), Track("Empty", null, ""), Track("Blank", "  ", null));

        List<ResponseLyricsLookup>? result = await Service().Search("Song", "Artist", null, Token);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task AtMostMaxCount_AreReturned()
    {
        _handler.Body = Tracks([.. Enumerable.Range(0, 30).Select(x => Track($"Song {x}", "words", null))]);

        List<ResponseLyricsLookup>? result = await Service().Search("Song", null, null, Token);

        Assert.NotNull(result);
        Assert.Equal(_config.MaxCount, result.Count);
        Assert.Equal(20, result.Count);
    }

    [Fact]
    public async Task TextOverTheLimit_IsLeftOut_AndLongNames_AreCutTo255()
    {
        _handler.Body = Tracks(Track("Too long", new('a', LyricsLimit.MaxTextLength + 1), null), Track(new('t', 300), "words", null, artist: new('r', 300), album: new('l', 300)));

        List<ResponseLyricsLookup>? result = await Service().Search("Song", null, null, Token);

        Assert.NotNull(result);
        ResponseLyricsLookup only = Assert.Single(result);
        Assert.Equal(255, only.Title.Length);
        Assert.Equal(255, only.Artist!.Length);
        Assert.Equal(255, only.Album!.Length);
    }

    [Fact]
    public async Task ABlankAlbum_BecomesNull_AndTheDurationIsRounded()
    {
        _handler.Body = Tracks(Track("Song", "words", null, duration: 201, album: " "));

        List<ResponseLyricsLookup>? result = await Service().Search("Song", null, null, Token);

        ResponseLyricsLookup only = Assert.Single(result!);
        Assert.Null(only.Album);
        Assert.Equal(201, only.DurationSeconds);
    }

    [Fact]
    public async Task TheTerms_AreEscapedInTheRequest()
    {
        _handler.Body = "[]";

        await Service().Search("Tom & Jerry \"#1\"", "Björk", null, Token);

        (string url, string agent) = Assert.Single(_handler.RequestList);
        Assert.Contains("track_name=Tom%20%26%20Jerry%20%22%231%22", url);
        Assert.Contains("artist_name=Bj%C3%B6rk", url);
        Assert.DoesNotContain("album_name", url);
        Assert.StartsWith("Noxy.NET.MediaPlayer/", agent);
    }

    [Fact]
    public async Task AContact_IsAddedToTheUserAgent()
    {
        _config.Contact = "owner@example.com";
        _handler.Body = "[]";

        await Service().Search("Song", null, null, Token);

        Assert.Contains("(owner@example.com)", Assert.Single(_handler.RequestList).Agent);
    }

    [Fact]
    public async Task WithoutATitle_TheArtistIsSearchedWithQ()
    {
        _handler.Body = "[]";

        await Service().Search(null, "Eagles", null, Token);

        string url = Assert.Single(_handler.RequestList).Url;
        Assert.Contains("q=Eagles", url);
        Assert.DoesNotContain("track_name", url);
    }

    [Fact]
    public async Task WithNothingToSearchFor_NoRequestIsSent()
    {
        List<ResponseLyricsLookup>? result = await Service().Search(" ", null, "Album", Token);

        Assert.NotNull(result);
        Assert.Empty(result);
        Assert.Empty(_handler.RequestList);
    }

    [Fact]
    public async Task ABadStatus_AnUnreadableBody_OrATimeout_GiveNull()
    {
        _handler.Status = HttpStatusCode.InternalServerError;
        Assert.Null(await Service().Search("Song", null, null, Token));

        _handler.Status = HttpStatusCode.OK;
        _handler.Body = "not json";
        Assert.Null(await Service().Search("Song", null, null, Token));

        _handler.Body = "{}";
        Assert.Null(await Service().Search("Song", null, null, Token));

        _handler.Throw = new TaskCanceledException("timeout");
        Assert.Null(await Service().Search("Song", null, null, Token));
    }

    [Fact]
    public async Task TheCallersCancellation_IsNotSwallowed()
    {
        using CancellationTokenSource source = new();
        await source.CancelAsync();
        _handler.Throw = new OperationCanceledException(source.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service().Search("Song", null, null, source.Token));
    }

    [Fact]
    public async Task Requests_AreSentOneAtATime()
    {
        _handler.Body = "[]";
        _handler.Delay = TimeSpan.FromMilliseconds(30);
        LrclibLyricsSourceService service = Service();

        await Task.WhenAll(service.Search("One", null, null, Token), service.Search("Two", null, null, Token), service.Search("Three", null, null, Token));

        Assert.Equal(1, _handler.MaxParallel);
        Assert.Equal(3, _handler.RequestList.Count);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private int _active;

        public string Body { get; set; } = "[]";
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public Exception? Throw { get; set; }
        public TimeSpan Delay { get; set; }
        public int MaxParallel { get; private set; }
        public List<(string Url, string Agent)> RequestList { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestList.Add((request.RequestUri?.AbsoluteUri ?? string.Empty, request.Headers.UserAgent.ToString()));
            MaxParallel = Math.Max(MaxParallel, Interlocked.Increment(ref _active));
            try
            {
                if (Delay > TimeSpan.Zero) await Task.Delay(Delay, cancellationToken);
                if (Throw is not null) throw Throw;

                return new(Status) { Content = new StringContent(Body, Encoding.UTF8, "application/json") };
            }
            finally
            {
                Interlocked.Decrement(ref _active);
            }
        }
    }
}
