using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Requests.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FrontendLyricsLookupFlowTest
{
    [Fact]
    public async Task LookUpAndCreate_WorkThroughTheRealClient()
    {
        FakeLyricsSourceService source = new();
        await using ApiFactory factory = new([], services => services.AddSingleton<ILyricsSourceService>(source));
        string email = $"{Guid.CreateVersion7()}@example.com";
        await new MediaApiClient(factory).SignUp(email);
        await using FrontendClient frontend = await FrontendClient.CreateSignedIn(factory, email);
        LyricsService service = new(frontend.Api, frontend.Sync);

        List<ResponseLyricsLookup> candidateList = await service.LookUp(new(" Tom & Jerry \"#1\" ", "Björk", " "));
        ResponseLyrics created = await service.Create(new RequestCreateLyrics { Title = "Africa", Artist = "Toto", Text = candidateList.Single().Text });
        ApiException conflict = await Assert.ThrowsAsync<ApiException>(() => service.Create(new RequestCreateLyrics { Title = "AFRICA", Artist = "Toto", Text = "other" }));
        ResponseLyrics replaced = await service.Create(new RequestCreateLyrics { Title = "AFRICA", Artist = "Toto", Text = "other", Replace = true });

        // The terms reach the source exactly as typed, without the blank one.
        Assert.Equal(("Tom & Jerry \"#1\"", "Björk", null), Assert.Single(source.CallList));
        Assert.Equal("Africa", candidateList.Single().Title);
        Assert.Equal(("Africa", "Toto", true), (created.Title, created.Artist, created.IsTimed));
        Assert.Equal(HttpStatusCode.Conflict, conflict.Status);
        Assert.Equal(created.ID, replaced.ID);
        Assert.Equal("other", (await service.GetSource(created.ID)).Text);
    }

    [Fact]
    public async Task LookUp_WhenTheSourceCannotBeReached_ThrowsAnApiException503()
    {
        FakeLyricsSourceService source = new() { Answer = null };
        await using ApiFactory factory = new([], services => services.AddSingleton<ILyricsSourceService>(source));
        string email = $"{Guid.CreateVersion7()}@example.com";
        await new MediaApiClient(factory).SignUp(email);
        await using FrontendClient frontend = await FrontendClient.CreateSignedIn(factory, email);
        LyricsService service = new(frontend.Api, frontend.Sync);

        ApiException exception = await Assert.ThrowsAsync<ApiException>(() => service.LookUp(new("Africa", null, null)));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.Status);
    }
}
