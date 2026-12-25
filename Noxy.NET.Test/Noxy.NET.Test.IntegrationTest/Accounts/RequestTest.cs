using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

public class RequestTest
{
    private const string Person = "person@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Request_IsKeptOnce_AndShowsInAccess()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);
        HttpClient person = (await factory.SignIn(Idle, Person)).Client;
        Assert.False((await person.Access(Idle)).IsRequested);

        using HttpResponseMessage first = await person.PostAsync($"/apps/{Idle}/Access/Request", null, Token);
        using HttpResponseMessage second = await person.PostAsync($"/apps/{Idle}/Access/Request", null, Token);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.True((await person.Access(Idle)).IsRequested);
        Assert.Equal(1, await factory.Query(x => x.Request.CountAsync(Token)));
    }

    [Fact]
    public async Task Request_WithAccess_IsAConflict()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        HttpClient person = (await factory.SignUp(Music, Person)).Client;

        using HttpResponseMessage response = await person.PostAsync($"/apps/{Music}/Access/Request", null, Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
