using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.Test.MediaPlayer.Fakes;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class GenreSuggestionTest
{
    private const string StatusPath = "/Admin/GenreSuggestions";

    private readonly FakeGenreSourceService _source = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ApiFactory Factory(string contact = "owner@example.com")
    {
        return new(new() { [ConfigurationPath.Combine(ConfigGenreSource.SectionName, nameof(ConfigGenreSource.Contact))] = contact }, services => services.AddSingleton<IGenreSourceService>(_source));
    }

    private static async Task<ApiAccount> Owner(ApiFactory factory)
    {
        HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync("/Auth/SignUp", new { email = ApiFactory.OwnerEmail, password = "a-long-enough-password", setupKey = ApiFactory.SetupKey }, Token);
        response.EnsureSuccessStatusCode();
        ResponseAuthentication authentication = await response.ReadJson<ResponseAuthentication>();

        return new(authentication.AccessToken, MediaApiClient.ReadSubject(authentication.AccessToken));
    }

    private static Task<HttpResponseMessage> TurnOn(MediaApiClient api, ApiAccount account)
    {
        return api.SendJson(account.Token, HttpMethod.Put, StatusPath, """{"isEnabled":true}""");
    }

    private static async Task<ResponseGenreSuggestionStatus> Status(MediaApiClient api, ApiAccount account)
    {
        return await (await api.GetPath(account.Token, StatusPath)).ReadJson<ResponseGenreSuggestionStatus>();
    }

    private static async Task<Guid> SongWithArtist(ApiFactory factory, MediaApiClient api, ApiAccount account)
    {
        Guid songID = await new ApiSeeder(factory).SeedMediaFile(account.UserID);
        HttpResponseMessage created = await api.SendJson(account.Token, HttpMethod.Post, "/Artist", """{"name":"Toto"}""");
        created.EnsureSuccessStatusCode();
        ResponseArtist artist = await created.ReadJson<ResponseArtist>();
        (await api.SendJson(account.Token, HttpMethod.Post, $"/Artist/{artist.ID}/MediaFileList", $$"""{"mediaFileIDList":["{{songID}}"]}""")).EnsureSuccessStatusCode();

        return songID;
    }

    private static Task<HttpResponseMessage> Suggest(MediaApiClient api, ApiAccount account, Guid songID)
    {
        return api.GetPath(account.Token, $"/Media/{songID}/GenreSuggestionList");
    }

    [Fact]
    public async Task TheSwitchIsOffUntilAnAdministratorTurnsItOn()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount owner = await Owner(factory);
        ApiAccount user = await api.SignUp("a@example.com");

        ResponseGenreSuggestionStatus before = await Status(api, user);
        HttpResponseMessage byUser = await TurnOn(api, user);
        HttpResponseMessage byOwner = await TurnOn(api, owner);
        ResponseGenreSuggestionStatus after = await Status(api, user);

        Assert.True(before.IsAvailable);
        Assert.False(before.IsEnabled);
        Assert.Equal(HttpStatusCode.Forbidden, byUser.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byOwner.StatusCode);
        Assert.True(after.IsEnabled);
    }

    [Fact]
    public async Task WithoutAContact_ItIsNeitherAvailableNorEnabled_AndNothingIsLookedUp()
    {
        await using ApiFactory factory = Factory(string.Empty);
        MediaApiClient api = new(factory);
        ApiAccount owner = await Owner(factory);
        await TurnOn(api, owner);
        Guid songID = await SongWithArtist(factory, api, owner);

        ResponseGenreSuggestionStatus status = await Status(api, owner);
        HttpResponseMessage response = await Suggest(api, owner, songID);

        Assert.False(status.IsAvailable);
        Assert.False(status.IsEnabled);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_source.CallList);
    }

    [Fact]
    public async Task WithTheSwitchOff_ASuggestionIsRefused_AndNothingIsLookedUp()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount user = await api.SignUp("a@example.com");
        Guid songID = await SongWithArtist(factory, api, user);

        HttpResponseMessage response = await Suggest(api, user, songID);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_source.CallList);
    }

    [Fact]
    public async Task ASongOfTheUser_GetsTheSourcesGenres()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        await TurnOn(api, await Owner(factory));
        ApiAccount user = await api.SignUp("a@example.com");
        Guid songID = await SongWithArtist(factory, api, user);

        HttpResponseMessage response = await Suggest(api, user, songID);

        Assert.Equal(["rock", "pop"], await response.ReadJson<List<string>>());
        Assert.Equal(("Already here", "Toto", null), Assert.Single(_source.CallList));
    }

    [Fact]
    public async Task ASongWithNoArtist_GetsNothing_WithoutAskingTheSource()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount owner = await Owner(factory);
        await TurnOn(api, owner);
        Guid songID = await new ApiSeeder(factory).SeedMediaFile(owner.UserID);

        HttpResponseMessage response = await Suggest(api, owner, songID);

        Assert.Empty(await response.ReadJson<List<string>>());
        Assert.Empty(_source.CallList);
    }

    [Fact]
    public async Task AnotherUsersSong_IsNotFound()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount owner = await Owner(factory);
        await TurnOn(api, owner);
        Guid songID = await SongWithArtist(factory, api, owner);
        ApiAccount other = await api.SignUp("a@example.com");

        HttpResponseMessage response = await Suggest(api, other, songID);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_source.CallList);
    }

    [Fact]
    public async Task ASourceThatCannotBeAsked_AnswersServiceUnavailable()
    {
        await using ApiFactory factory = Factory();
        MediaApiClient api = new(factory);
        ApiAccount owner = await Owner(factory);
        await TurnOn(api, owner);
        Guid songID = await SongWithArtist(factory, api, owner);
        _source.Answer = null;

        HttpResponseMessage response = await Suggest(api, owner, songID);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
