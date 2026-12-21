using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.Test.MediaPlayer.Fakes;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class LyricsLookupTest
{
    private readonly FakeLyricsSourceService _source = new();

    private ApiFactory Factory()
    {
        return new([], services => services.AddSingleton<ILyricsSourceService>(_source));
    }

    [Fact]
    public async Task Lookup_ReturnsTheSourcesCandidates_AndPassesTheTerms()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        HttpResponseMessage response = await api.GetPath(user.Token, "/Lyrics/Lookup?title=Africa&artist=Toto&album=Toto%20IV");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ResponseLyricsLookup candidate = Assert.Single(await response.ReadJson<List<ResponseLyricsLookup>>());
        Assert.Equal("Africa", candidate.Title);
        Assert.True(candidate.IsTimed);
        Assert.Equal("[00:01.00]I hear the drums", candidate.Text);
        Assert.Equal(("Africa", "Toto", "Toto IV"), Assert.Single(_source.CallList));
    }

    [Fact]
    public async Task Lookup_WithoutTitleAndArtist_Is400_AndDoesNotCallTheSource()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        HttpResponseMessage response = await api.GetPath(user.Token, "/Lyrics/Lookup?album=Toto%20IV");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_source.CallList);
    }

    [Fact]
    public async Task Lookup_WhenTheSourceCannotBeAsked_Is503()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        _source.Answer = null;

        HttpResponseMessage response = await api.GetPath(user.Token, "/Lyrics/Lookup?title=Africa");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Lookup_WhenSignedOut_Is401()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);

        HttpResponseMessage response = await api.GetPath(null, "/Lyrics/Lookup?title=Africa");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(_source.CallList);
    }
}
