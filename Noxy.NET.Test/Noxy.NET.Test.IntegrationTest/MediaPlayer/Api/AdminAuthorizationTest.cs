using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.MediaPlayer.Fixtures.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Api;

// Every admin action behind the real pipeline: who is let in, who is not, and that a removal works at once.
public class AdminAuthorizationTest : IDisposable
{
    private const string Password = "a-long-enough-password";

    // The tests make many accounts, which the sign-up rate limit would stop.
    private readonly ApiFactory _factory = new(new() { [ConfigurationPath.Combine(ConfigRateLimitAuth.SectionName, nameof(ConfigRateLimitAuth.PermitLimit))] = "10000" });
    private readonly MediaApiClient _api;
    private readonly HttpClient _client;
    private readonly Guid _someID = Guid.CreateVersion7();

    public AdminAuthorizationTest()
    {
        _api = new(_factory);
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // The method, the url, a body that is valid for it, and the rights of which at least one lets a user in. A null set means only an administrator.
    private IEnumerable<(HttpMethod Method, string Url, object? Body, RightEnum? AnyOf)> Cases()
    {
        yield return (HttpMethod.Post, "/Admin/Invites", new { email = "x@example.com", expiryMinutes = 60 }, RightEnum.ManageInvites);
        yield return (HttpMethod.Get, "/Admin/Invites", null, RightEnum.ManageInvites);
        yield return (HttpMethod.Get, "/Admin/Invites/Options", null, RightEnum.ManageInvites);
        yield return (HttpMethod.Post, $"/Admin/Invites/{_someID}/Revoke", null, RightEnum.ManageInvites);
        yield return (HttpMethod.Get, "/Admin/Roles", null, RightEnum.ManageUsers | RightEnum.ManageRoles);
        yield return (HttpMethod.Post, "/Admin/Roles", new { name = "Created", rights = 0 }, RightEnum.ManageRoles);
        yield return (HttpMethod.Put, $"/Admin/Roles/{_someID}", new { name = "Renamed", rights = 0 }, RightEnum.ManageRoles);
        yield return (HttpMethod.Delete, $"/Admin/Roles/{_someID}", null, RightEnum.ManageRoles);
        yield return (HttpMethod.Get, "/Admin/Users", null, RightEnum.ManageUsers | RightEnum.RemoveUsers);
        yield return (HttpMethod.Put, $"/Admin/Users/{_someID}/Role", new { roleID = (Guid?)null }, RightEnum.ManageUsers);
        yield return (HttpMethod.Post, $"/Admin/Users/{_someID}/SoftRemove", null, RightEnum.RemoveUsers);
        yield return (HttpMethod.Post, $"/Admin/Users/{_someID}/Restore", null, RightEnum.RemoveUsers);
        yield return (HttpMethod.Post, $"/Admin/Users/{_someID}/HardRemove", null, RightEnum.RemoveUsers);
        yield return (HttpMethod.Get, "/Admin/Registration/DefaultRole", null, RightEnum.ManageUsers);
        yield return (HttpMethod.Put, "/Admin/Registration/DefaultRole", new { roleID = (Guid?)null }, RightEnum.ManageUsers);
        yield return (HttpMethod.Put, "/Admin/Registration/Mode", new { mode = "InviteOnly" }, null);
    }

    private async Task<HttpStatusCode> Send(HttpMethod method, string url, object? body, string? token)
    {
        using HttpRequestMessage request = new(method, url);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (token is not null) request.Headers.Authorization = new("Bearer", token);

        using HttpResponseMessage response = await _client.SendAsync(request, Token);
        return response.StatusCode;
    }

    // A new account that holds a role with exactly these rights; none for no role.
    private async Task<ApiAccount> AccountWith(RightEnum rights)
    {
        ApiAccount account = await _api.SignUp($"{Guid.CreateVersion7()}@example.com");
        if (rights == RightEnum.None) return account;

        IUnitOfWorkFactory factory = _factory.Services.GetRequiredService<IUnitOfWorkFactory>();
        EntityRole role = new() { Name = $"Role {Guid.CreateVersion7()}", Rights = rights };
        await using IUnitOfWork uow = factory.Create();
        uow.Admin.AddRole(role);
        await uow.Commit(Token);
        await uow.Admin.SetUserRole(account.UserID, role.ID, Token);
        return account;
    }

    // The owner of the server: listed in the config, and proves it with the setup key.
    private async Task<ApiAccount> Owner()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/Auth/SignUp", new { email = ApiFactory.OwnerEmail, password = Password, setupKey = ApiFactory.SetupKey }, Token);
        response.EnsureSuccessStatusCode();
        ResponseAuthentication authentication = await response.ReadJson<ResponseAuthentication>();
        return new(authentication.AccessToken, MediaApiClient.ReadSubject(authentication.AccessToken));
    }

    [Fact]
    public async Task EveryAdminAction_RefusesAnAnonymousCaller()
    {
        foreach ((HttpMethod method, string url, object? body, RightEnum? _) in Cases())
        {
            Assert.True(HttpStatusCode.Unauthorized == await Send(method, url, body, null), $"{method} {url}");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await Send(HttpMethod.Get, "/Admin/Rights/Mine", null, null));
    }

    [Fact]
    public async Task EveryAdminAction_RefusesASignedInUserWithoutTheRight()
    {
        ApiAccount noRights = await AccountWith(RightEnum.None);

        foreach ((HttpMethod method, string url, object? body, RightEnum? _) in Cases())
        {
            Assert.True(HttpStatusCode.Forbidden == await Send(method, url, body, noRights.Token), $"{method} {url}");
        }
    }

    [Fact]
    public async Task EveryAdminAction_RefusesAUserWhoHoldsEveryOtherRight()
    {
        foreach ((HttpMethod method, string url, object? body, RightEnum? anyOf) in Cases())
        {
            // For the administrator only action this is every right there is: no role can ever hold it.
            ApiAccount account = await AccountWith(RightSet.All & ~(anyOf ?? RightEnum.None));

            Assert.True(HttpStatusCode.Forbidden == await Send(method, url, body, account.Token), $"{method} {url}");
        }
    }

    [Fact]
    public async Task EveryAdminAction_LetsInAUserWithTheRight()
    {
        foreach ((HttpMethod method, string url, object? body, RightEnum? anyOf) in Cases())
        {
            if (anyOf is null) continue;

            ApiAccount account = await AccountWith(anyOf.Value);
            HttpStatusCode status = await Send(method, url, body, account.Token);

            Assert.True(status is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden) && (int)status < 500, $"{method} {url} answered {status}");
        }
    }

    [Fact]
    public async Task OnlyAnAdministrator_ChangesTheRegistrationMode()
    {
        ApiAccount owner = await Owner();

        Assert.Equal(HttpStatusCode.NoContent, await Send(HttpMethod.Put, "/Admin/Registration/Mode", new { mode = "InviteOnly" }, owner.Token));

        using HttpResponseMessage response = await _client.GetAsync("/Auth/RegistrationMode", Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("InviteOnly", await response.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task TheRegistrationMode_IsReadableWithoutSigningIn()
    {
        using HttpResponseMessage response = await _client.GetAsync("/Auth/RegistrationMode", Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task MyRights_AnswersAnySignedInUser_WithTheirRightsAndRole()
    {
        ApiAccount account = await AccountWith(RightEnum.ManageInvites);

        using HttpRequestMessage request = new(HttpMethod.Get, "/Admin/Rights/Mine");
        request.Headers.Authorization = new("Bearer", account.Token);
        using HttpResponseMessage response = await _client.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ResponseMyRights rights = await response.ReadJson<ResponseMyRights>();
        Assert.Equal((int)RightEnum.ManageInvites, rights.Rights);
        Assert.False(rights.IsAdministrator);
        Assert.NotNull(rights.RoleName);
    }

    [Fact]
    public async Task ASoftRemovedUsersStillValidToken_StopsWorkingAtOnce_AndWorksAgainAfterRestore()
    {
        ApiAccount admin = await AccountWith(RightEnum.RemoveUsers);
        ApiAccount target = await AccountWith(RightEnum.None);
        Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Get, "/Admin/Rights/Mine", null, target.Token));

        Assert.Equal(HttpStatusCode.NoContent, await Send(HttpMethod.Post, $"/Admin/Users/{target.UserID}/SoftRemove", null, admin.Token));
        Assert.Equal(HttpStatusCode.Unauthorized, await Send(HttpMethod.Get, "/Admin/Rights/Mine", null, target.Token));

        Assert.Equal(HttpStatusCode.NoContent, await Send(HttpMethod.Post, $"/Admin/Users/{target.UserID}/Restore", null, admin.Token));
        Assert.Equal(HttpStatusCode.OK, await Send(HttpMethod.Get, "/Admin/Rights/Mine", null, target.Token));
    }

    [Fact]
    public async Task AHardRemovedUser_CannotSignInOrSignUpAgain()
    {
        ApiAccount admin = await AccountWith(RightEnum.RemoveUsers);
        string email = $"{Guid.CreateVersion7()}@example.com";
        ApiAccount target = await _api.SignUp(email);

        Assert.Equal(HttpStatusCode.NoContent, await Send(HttpMethod.Post, $"/Admin/Users/{target.UserID}/HardRemove", null, admin.Token));

        Assert.Equal(HttpStatusCode.Unauthorized, await Send(HttpMethod.Get, "/Admin/Rights/Mine", null, target.Token));
        Assert.Equal(HttpStatusCode.Unauthorized, await Send(HttpMethod.Post, "/Auth/SignIn", new { email, password = Password }, null));
        Assert.Equal(HttpStatusCode.Forbidden, await Send(HttpMethod.Post, "/Auth/SignUp", new { email, password = Password }, null));
    }
}
