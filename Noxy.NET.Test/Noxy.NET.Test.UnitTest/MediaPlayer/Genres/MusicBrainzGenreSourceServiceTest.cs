using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Genres;

public class MusicBrainzGenreSourceServiceTest
{
    private const string Match = """{"recordings":[{"id":"rec","score":100}]}""";

    private readonly FakeTimeProvider _time = new();
    private readonly ConfigGenreSource _config = new() { Contact = "owner@example.com", RequestSpacingMilliseconds = 0, RetryDelayMilliseconds = 0 };
    private readonly StubHandler _handler = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private MusicBrainzGenreSourceService Service()
    {
        return new(new(_handler), Options.Create(_config), _time, NullLogger<MusicBrainzGenreSourceService>.Instance);
    }

    private static string Genres(params (string Name, int Count)[] list)
    {
        return $$"""{"genres":[{{string.Join(',', list.Select(x => $$"""{"name":"{{x.Name}}","count":{{x.Count}}}"""))}}]}""";
    }

    [Fact]
    public async Task TheRecordingsGenres_AreSortedByVotes_WithoutUnvotedOnes_UpToTheLimit()
    {
        _config.MaxCount = 2;
        _handler.Map["recording?"] = Match;
        _handler.Map["recording/rec"] = Genres(("pop", 2), ("unvoted", 0), ("rock", 9), ("jazz", 1));

        Assert.Equal(["rock", "pop"], await Service().Find("Africa", "Toto", null, Token));
        Assert.Equal(2, _handler.RequestList.Count);
    }

    // A recording as it is looked up: its own genres, those of the release groups it is on and those of its artist.
    private static string Recording(string own, string single, string album, string artist)
    {
        return $$$"""{"genres":[{{{own}}}],"releases":[{"release-group":{"id":"single","title":"Africa","genres":[{{{single}}}]}},{"release-group":{"id":"album","title":"Toto IV","genres":[{{{album}}}]}}],"artist-credit":[{"artist":{"id":"art","genres":[{{{artist}}}]}}]}""";
    }

    private static string Genre(string name) => $$"""{"name":"{{name}}","count":1}""";

    [Fact]
    public async Task WithNoRecordingGenres_TheReleaseGroupOfTheAlbumIsUsed()
    {
        _handler.Map["recording?"] = Match;
        _handler.Map["recording/rec"] = Recording("", Genre("pop"), Genre("rock"), Genre("soft rock"));

        Assert.Equal(["rock"], await Service().Find("Africa", "Toto", "toto iv", Token));
        Assert.Equal(2, _handler.RequestList.Count);
    }

    [Fact]
    public async Task WithNoRecordingOrReleaseGroupGenres_TheArtistsAreUsed()
    {
        _handler.Map["recording?"] = Match;
        _handler.Map["recording/rec"] = Recording("", "", "", Genre("soft rock"));

        Assert.Equal(["soft rock"], await Service().Find("Africa", "Toto", null, Token));
        Assert.Equal(2, _handler.RequestList.Count);
    }

    [Fact]
    public async Task TheLookup_AsksForEverythingAtOnce()
    {
        _handler.Map["recording?"] = Match;

        await Service().Find("Africa", "Toto", null, Token);

        Assert.Contains("inc=genres+artist-credits+releases+release-groups", _handler.RequestList[1].Url);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task ABusySource_IsAskedAgain(HttpStatusCode status)
    {
        _handler.Map["recording?"] = Match;
        _handler.Map["recording/rec"] = Genres(("rock", 1));
        _handler.StatusQueue.Enqueue(HttpStatusCode.OK);
        _handler.StatusQueue.Enqueue(status);
        _handler.StatusQueue.Enqueue(status);

        Assert.Equal(["rock"], await Service().Find("Africa", "Toto", null, Token));
        Assert.Equal(4, _handler.RequestList.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, 3)]
    [InlineData(HttpStatusCode.BadRequest, 1)]
    public async Task AFailingRequest_IsGivenUpOn(HttpStatusCode status, int requestCount)
    {
        _handler.Status = status;

        Assert.Null(await Service().Find("Africa", "Toto", null, Token));
        Assert.Equal(requestCount, _handler.RequestList.Count);
    }

    [Fact]
    public async Task EachRetry_WaitsLongerThanTheOneBefore()
    {
        _config.RetryDelayMilliseconds = 2000;
        _handler.Status = HttpStatusCode.ServiceUnavailable;

        Task<List<string>?> find = Service().Find("Africa", "Toto", null, Token);

        Assert.Single(_handler.RequestList);
        _time.Advance(TimeSpan.FromSeconds(2));
        await WaitForRequests(2);
        _time.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(2, _handler.RequestList.Count);
        _time.Advance(TimeSpan.FromSeconds(2));
        Assert.Null(await find);
        Assert.Equal(3, _handler.RequestList.Count);
    }

    // The request after a wait is sent on another thread.
    private async Task WaitForRequests(int count)
    {
        for (int i = 0; i < 500 && _handler.RequestList.Count < count; i++) await Task.Delay(10, Token);
        Assert.Equal(count, _handler.RequestList.Count);
    }

    [Fact]
    public async Task AMatchBelowTheScore_GivesNothing()
    {
        _handler.Map["recording?"] = """{"recordings":[{"id":"rec","score":89}]}""";

        List<string>? result = await Service().Find("Africa", "Toto", null, Token);

        Assert.NotNull(result);
        Assert.Empty(result);
        Assert.Single(_handler.RequestList);
    }

    [Fact]
    public async Task TheSameSongAgain_IsAnsweredFromTheCache_UntilItExpires()
    {
        _handler.Map["recording?"] = """{"recordings":[]}""";
        MusicBrainzGenreSourceService service = Service();

        await service.Find("Africa", "Toto", null, Token);
        await service.Find("AFRICA", "toto", null, Token);
        Assert.Single(_handler.RequestList);

        _time.Advance(TimeSpan.FromHours(25));
        await service.Find("Africa", "Toto", null, Token);
        Assert.Equal(2, _handler.RequestList.Count);
    }

    [Fact]
    public async Task RequestsAreSpacedApart()
    {
        _config.RequestSpacingMilliseconds = 1000;
        _handler.Map["recording?"] = Match;
        _handler.Map["recording/rec"] = Genres(("rock", 1));

        Task<List<string>?> find = Service().Find("Africa", "Toto", null, Token);

        Assert.Single(_handler.RequestList);
        Assert.False(find.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(["rock"], await find);
    }

    [Fact]
    public async Task QuotesInTheTitle_AreEscaped_AndTheContactIsSent()
    {
        _handler.Map["recording?"] = """{"recordings":[]}""";

        await Service().Find("Say \"Hi\"", "Toto", null, Token);

        (string url, string agent) = Assert.Single(_handler.RequestList);
        Assert.Contains("recording:\"Say \\\"Hi\\\"\" AND artist:\"Toto\"", Uri.UnescapeDataString(url));
        Assert.Contains("owner@example.com", agent);
    }

    [Fact]
    public async Task AFailedRequest_GivesNull_AndIsAskedAgain()
    {
        _handler.Status = HttpStatusCode.ServiceUnavailable;
        _handler.Map["recording?"] = """{"recordings":[]}""";
        MusicBrainzGenreSourceService service = Service();

        Assert.Null(await service.Find("Africa", "Toto", null, Token));
        _handler.Status = HttpStatusCode.OK;

        Assert.NotNull(await service.Find("Africa", "Toto", null, Token));
    }

    [Fact]
    public async Task WithoutAContact_NothingIsSent()
    {
        _config.Contact = " ";

        Assert.Null(await Service().Find("Africa", "Toto", null, Token));
        Assert.Empty(_handler.RequestList);
    }

    // Answers by the start of the path after the base address.
    private sealed class StubHandler : HttpMessageHandler
    {
        public Dictionary<string, string> Map { get; } = [];
        public List<(string Url, string Agent)> RequestList { get; } = [];
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        // The statuses of the next requests, before Status applies.
        public Queue<HttpStatusCode> StatusQueue { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string url = request.RequestUri?.AbsoluteUri ?? string.Empty;
            RequestList.Add((url, request.Headers.UserAgent.ToString()));
            string body = Map.FirstOrDefault(x => url.Contains($"/ws/2/{x.Key}")).Value ?? "{}";

            return Task.FromResult(new HttpResponseMessage(StatusQueue.TryDequeue(out HttpStatusCode next) ? next : Status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
