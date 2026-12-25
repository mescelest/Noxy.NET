using System.Net;

namespace Noxy.NET.Test.Accounts;

public class RoleTest
{
    private const string Person = "person@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<ResponseAppRole> Create(HttpClient client, string app, string name, AppRightEnum rights = AppRightEnum.None)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync($"/apps/{app}/Roles", new RequestAppRoleSave { Name = name, Rights = (int)rights }, Token);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ResponseAppRole>(Token))!;
    }

    private static Task<HttpResponseMessage> SetSettings(HttpClient client, string app, RegistrationModeEnum mode, Guid roleID)
    {
        return client.PutAsJsonAsync($"/apps/{app}/Settings", new RequestAppSettings { Mode = mode, DefaultRoleID = roleID }, Token);
    }

    [Theory]
    [InlineData("User")]
    [InlineData("Administrator")]
    public async Task BuiltInRoles_CannotBeChangedOrDeleted(string name)
    {
        using AccountsApiFactory factory = new();
        HttpClient owner = await factory.Owner(Music);
        Guid role = await factory.RoleID(Music, name);

        using HttpResponseMessage changed = await owner.PutAsJsonAsync($"/apps/{Music}/Roles/{role}", new RequestAppRoleSave { Name = "Else" }, Token);
        using HttpResponseMessage deleted = await owner.DeleteAsync($"/apps/{Music}/Roles/{role}", Token);

        Assert.Equal(HttpStatusCode.Forbidden, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deleted.StatusCode);
    }

    [Fact]
    public async Task Role_CanBeMadeChangedAndDeleted_WithAUniqueName()
    {
        using AccountsApiFactory factory = new();
        HttpClient owner = await factory.Owner(Music);
        ResponseAppRole role = await Create(owner, Music, "Curator", AppRightEnum.Invite);

        using HttpResponseMessage taken = await owner.PostAsJsonAsync($"/apps/{Music}/Roles", new RequestAppRoleSave { Name = "curator" }, Token);
        using HttpResponseMessage changed = await owner.PutAsJsonAsync($"/apps/{Music}/Roles/{role.ID}", new RequestAppRoleSave { Name = "Keeper" }, Token);
        List<ResponseAppRole> roles = (await owner.GetFromJsonAsync<List<ResponseAppRole>>($"/apps/{Music}/Roles", Token))!;
        using HttpResponseMessage deleted = await owner.DeleteAsync($"/apps/{Music}/Roles/{role.ID}", Token);

        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        changed.EnsureSuccessStatusCode();
        Assert.Contains(roles, x => x is { Name: "Keeper", Rights: 0, IsBuiltIn: false });
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task Role_CannotHoldMoreThanItsEditor()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);
        await factory.GiveRole(Music, Person, AppRightEnum.ManageRoles);
        HttpClient editor = (await factory.SignIn(Music, Person)).Client;
        ResponseAppRole strong = await Create(await factory.Owner(Music), Music, "Strong", AppRightEnum.ManageUsers);

        using HttpResponseMessage made = await editor.PostAsJsonAsync($"/apps/{Music}/Roles", new RequestAppRoleSave { Name = "More", Rights = (int)AppRightEnum.Invite }, Token);
        using HttpResponseMessage weakened = await editor.PutAsJsonAsync($"/apps/{Music}/Roles/{strong.ID}", new RequestAppRoleSave { Name = "Strong" }, Token);
        using HttpResponseMessage unknown = await editor.PostAsJsonAsync($"/apps/{Music}/Roles", new RequestAppRoleSave { Name = "Odd", Rights = 64 }, Token);

        Assert.Equal(HttpStatusCode.Forbidden, made.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, weakened.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
    }

    [Fact]
    public async Task UsedOrDefaultRole_CannotBeDeleted()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);
        await factory.GiveRole(Music, Person, AppRightEnum.Invite);
        HttpClient owner = await factory.Owner(Music);
        ResponseAppRole chosen = await Create(owner, Music, "Chosen");
        (await SetSettings(owner, Music, RegistrationModeEnum.Open, chosen.ID)).EnsureSuccessStatusCode();

        using HttpResponseMessage held = await owner.DeleteAsync($"/apps/{Music}/Roles/{await factory.RoleID(Music, "Rights 1")}", Token);
        using HttpResponseMessage isDefault = await owner.DeleteAsync($"/apps/{Music}/Roles/{chosen.ID}", Token);

        Assert.Equal(HttpStatusCode.Conflict, held.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, isDefault.StatusCode);
    }

    [Fact]
    public async Task ANewSignUp_GetsTheChosenDefault()
    {
        using AccountsApiFactory factory = new();
        HttpClient owner = await factory.Owner(Music);
        ResponseAppRole listener = await Create(owner, Music, "Listener");
        (await SetSettings(owner, Music, RegistrationModeEnum.Open, listener.ID)).EnsureSuccessStatusCode();

        ResponseAccess access = await (await factory.SignUp(Music, Person)).Client.Access(Music);

        Assert.Equal("Listener", access.RoleName);
        ResponseAppSettings? settings = await owner.GetFromJsonAsync<ResponseAppSettings>($"/apps/{Music}/Settings", Token);
        Assert.Equal((RegistrationModeEnum.Open, listener.ID), (settings!.Mode, settings.DefaultRoleID));
    }

    [Fact]
    public async Task Default_CannotBeAdministrator_OrAnotherAppsRole()
    {
        using AccountsApiFactory factory = new();
        HttpClient owner = await factory.Owner(Music);

        using HttpResponseMessage administrator = await SetSettings(owner, Music, RegistrationModeEnum.Open, await factory.RoleID(Music, "Administrator"));
        using HttpResponseMessage other = await SetSettings(owner, Music, RegistrationModeEnum.Open, await factory.RoleID(Idle, "User"));
        using HttpResponseMessage mode = await SetSettings(owner, Music, (RegistrationModeEnum)7, await factory.RoleID(Music, "User"));

        Assert.Equal(HttpStatusCode.BadRequest, administrator.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, other.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, mode.StatusCode);
    }

    [Fact]
    public async Task Settings_NeedAnAdministratorOfThatApp()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Idle, RegistrationModeEnum.Open);
        await factory.SignUp(Idle, Person);
        await factory.Owner(Idle);
        HttpClient owner = await factory.Owner(Idle);
        (await owner.PutRole(Idle, await factory.UserID(Person), await factory.RoleID(Idle, "Administrator"))).EnsureSuccessStatusCode();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        HttpClient onMusic = (await factory.SignIn(Music, Person)).Client;

        using HttpResponseMessage response = await onMusic.GetAsync($"/apps/{Music}/Settings", Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Roles_SayHowManyHoldThem_AndWhichIsDefault()
    {
        using AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);
        HttpClient owner = await factory.Owner(Music);

        List<ResponseAppRole> roles = (await owner.GetFromJsonAsync<List<ResponseAppRole>>($"/apps/{Music}/Roles", Token))!;

        Assert.Equal((2, true), roles.Where(x => x.Name == "User").Select(x => (x.UserCount, x.IsDefault)).Single());
        Assert.Equal((0, false), roles.Where(x => x.Name == "Administrator").Select(x => (x.UserCount, x.IsDefault)).Single());
    }

    [Fact]
    public async Task TheLoginServer_HasNothingToSet()
    {
        using AccountsApiFactory factory = new();
        HttpClient owner = await factory.Owner("accounts");

        using HttpResponseMessage settings = await SetSettings(owner, "accounts", RegistrationModeEnum.Open, await factory.RoleID("accounts", "User"));
        using HttpResponseMessage role = await owner.PostAsJsonAsync("/apps/accounts/Roles", new RequestAppRoleSave { Name = "More" }, Token);

        Assert.Equal(HttpStatusCode.Forbidden, settings.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, role.StatusCode);
    }
}
