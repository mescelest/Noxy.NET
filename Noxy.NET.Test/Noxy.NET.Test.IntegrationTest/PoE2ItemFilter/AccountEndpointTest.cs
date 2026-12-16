using System.Net;
using Noxy.NET.Shared.Accounts;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class AccountEndpointTest : IDisposable
{
    private readonly FilterApiFactory _factory = new();

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<HttpStatusCode> TrySignUp(string email, string? inviteCode = null, string? setupKey = null)
    {
        using HttpClient client = _factory.CreateClient();
        using HttpResponseMessage response = await client.PostAsJsonAsync("/Auth/SignUp", new RequestSignUp { Email = email, Password = FilterApiFactory.Password, InviteCode = inviteCode, SetupKey = setupKey }, Token);

        return response.StatusCode;
    }

    [Fact]
    public async Task FreshServer_AStranger_CannotRegister()
    {
        Assert.Equal(HttpStatusCode.Forbidden, await TrySignUp("stranger@example.com"));
    }

    [Fact]
    public async Task FreshServer_TheOwnersAddress_NeedsTheSetupKey()
    {
        Assert.Equal(HttpStatusCode.Forbidden, await TrySignUp(FilterApiFactory.OwnerEmail));
        Assert.Equal(HttpStatusCode.OK, await TrySignUp(FilterApiFactory.OwnerEmail, setupKey: FilterApiFactory.SetupKey));
    }

    [Fact]
    public async Task Status_NamesTheFilterServer()
    {
        using HttpClient client = _factory.CreateClient();

        ResponseServerStatus? status = await client.GetFromJsonAsync<ResponseServerStatus>("/Auth/Status", Token);

        Assert.Equal("Noxy.NET.PoE2ItemFilter", status?.Name);
    }

    [Fact]
    public async Task Invite_WorksOnce()
    {
        using HttpClient owner = await _factory.SignUpOwner();
        await FilterApiFactory.SetMode(owner, RegistrationModeEnum.InviteOnly);
        using HttpResponseMessage created = await owner.PostAsJsonAsync("/invites", new RequestInviteCreate { Email = "friend@example.com", ExpiryMinutes = 60 }, Token);
        string code = (await created.Content.ReadFromJsonAsync<ResponseInviteCreated>(Token))!.Code;

        Assert.Equal(HttpStatusCode.OK, await TrySignUp("friend@example.com", code));
        Assert.NotEqual(HttpStatusCode.OK, await TrySignUp("friend@example.com", code));

        List<ResponseInvite> inviteList = (await owner.GetFromJsonAsync<List<ResponseInvite>>("/invites", Token))!;
        Assert.Equal((InviteStatusEnum.Used, "friend@example.com"), (inviteList.Single().Status, inviteList.Single().UsedByEmail));
    }

    [Fact]
    public async Task Invite_Revoked_DoesNotWork()
    {
        using HttpClient owner = await _factory.SignUpOwner();
        await FilterApiFactory.SetMode(owner, RegistrationModeEnum.InviteOnly);
        using HttpResponseMessage created = await owner.PostAsJsonAsync("/invites", new RequestInviteCreate { Email = "friend@example.com", ExpiryMinutes = 60 }, Token);
        ResponseInviteCreated invite = (await created.Content.ReadFromJsonAsync<ResponseInviteCreated>(Token))!;

        using HttpResponseMessage revoked = await owner.DeleteAsync($"/invites/{invite.ID}", Token);

        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, await TrySignUp("friend@example.com", invite.Code));
    }

    [Fact]
    public async Task SignedIn_NotTheOwner_CannotInvite_OrChangeTheMode()
    {
        using HttpClient owner = await _factory.SignUpOwner();
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");

        using HttpResponseMessage invite = await other.PostAsJsonAsync("/invites", new RequestInviteCreate { Email = "x@example.com", ExpiryMinutes = 60 }, Token);
        using HttpResponseMessage list = await other.GetAsync("/invites", Token);
        using HttpResponseMessage mode = await other.PutAsJsonAsync("/registration-mode", new { mode = "Open" }, Token);

        Assert.Equal([HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden], [invite.StatusCode, list.StatusCode, mode.StatusCode]);
    }

    [Fact]
    public async Task RegistrationMode_IsClosedUntilSet()
    {
        using HttpClient client = _factory.CreateClient();

        Assert.Equal(RegistrationModeEnum.Closed, (await client.GetFromJsonAsync<ResponseRegistrationMode>("/Auth/RegistrationMode", Token))!.Mode);

        using HttpClient owner = await _factory.SignUpOwner();
        await FilterApiFactory.SetMode(owner, RegistrationModeEnum.Open);

        Assert.Equal(RegistrationModeEnum.Open, (await client.GetFromJsonAsync<ResponseRegistrationMode>("/Auth/RegistrationMode", Token))!.Mode);
    }
}
