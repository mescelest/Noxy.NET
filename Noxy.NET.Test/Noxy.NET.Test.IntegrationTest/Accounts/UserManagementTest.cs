using System.Net;

namespace Noxy.NET.Test.Accounts;

public class UserManagementTest
{
    private const string Person = "person@example.com";
    private const string Manager = "manager@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // An open media player with a person and a manager of users in it.
    private static async Task<(AccountsApiFactory Factory, HttpClient Manager)> Start()
    {
        AccountsApiFactory factory = new();
        await factory.SetMode(Music, RegistrationModeEnum.Open);
        await factory.SignUp(Music, Person);
        await factory.SignUp(Music, Manager);
        await factory.GiveRole(Music, Manager, AppRightEnum.ManageUsers);

        return (factory, (await factory.SignIn(Music, Manager)).Client);
    }

    [Fact]
    public async Task Users_ListsOnlyThisAppsPeople()
    {
        (AccountsApiFactory factory, HttpClient manager) = await Start();
        using AccountsApiFactory _ = factory;
        await factory.SetMode(Idle, RegistrationModeEnum.Open);
        await factory.SignUp(Idle, "idler@example.com");

        List<ResponseAppUser> users = await manager.Users(Music);

        Assert.Equal([Manager, Person], users.Select(x => x.Email).Order());
    }

    [Fact]
    public async Task Users_NeedsTheRight()
    {
        (AccountsApiFactory factory, _) = await Start();
        using AccountsApiFactory owned = factory;

        using HttpResponseMessage response = await (await factory.SignIn(Music, Person)).Client.GetAsync($"/apps/{Music}/Users", Token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TakingTheRole_ShutsThemOut_EvenInAnOpenApp()
    {
        (AccountsApiFactory factory, HttpClient manager) = await Start();
        using AccountsApiFactory _ = factory;

        using HttpResponseMessage response = await manager.PutRole(Music, await factory.UserID(Person), null);

        response.EnsureSuccessStatusCode();
        Assert.False((await (await factory.SignIn(Music, Person)).Client.Access(Music)).HasAccess);
        Assert.Null((await manager.Users(Music)).Single(x => x.Email == Person).RoleID);
    }

    [Theory]
    [InlineData(Manager)]
    [InlineData(AccountsApiFactory.OwnerEmail)]
    [InlineData(Person)]
    public async Task Manager_CannotTouchThemselves_TheOwner_OrSomeoneStronger(string target)
    {
        (AccountsApiFactory factory, HttpClient manager) = await Start();
        using AccountsApiFactory _ = factory;
        await factory.Owner(Music);
        await factory.GiveRole(Music, Person, AppRightEnum.ManageRoles);

        using HttpResponseMessage response = await manager.PutRole(Music, await factory.UserID(target), null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OnlyTheOwner_GivesAdministrator()
    {
        (AccountsApiFactory factory, HttpClient manager) = await Start();
        using AccountsApiFactory _ = factory;
        HttpClient owner = await factory.Owner(Music);
        Guid person = await factory.UserID(Person);
        Guid administrator = await factory.RoleID(Music, "Administrator");

        using HttpResponseMessage refused = await manager.PutRole(Music, person, administrator);
        using HttpResponseMessage given = await owner.PutRole(Music, person, administrator);

        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, given.StatusCode);
    }

    [Fact]
    public async Task AddByEmail_GivesAnExistingAccountTheRole()
    {
        (AccountsApiFactory factory, _) = await Start();
        using AccountsApiFactory owned = factory;
        HttpClient owner = await factory.Owner(Idle);
        Guid role = await factory.RoleID(Idle, "User");

        using HttpResponseMessage unknown = await owner.PostAsJsonAsync($"/apps/{Idle}/Users", new RequestUserAdd { Email = "nobody@example.com", RoleID = role }, Token);
        using HttpResponseMessage added = await owner.PostAsJsonAsync($"/apps/{Idle}/Users", new RequestUserAdd { Email = "Person@Example.com", RoleID = role }, Token);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.Contains(await owner.Users(Idle), x => x.Email == Person);
        Assert.Equal(Person, Assert.Single(factory.Mail.SentList).To);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARequest_IsAnswered(bool isApproved)
    {
        (AccountsApiFactory factory, _) = await Start();
        using AccountsApiFactory owned = factory;
        HttpClient owner = await factory.Owner(Idle);
        HttpClient person = (await factory.SignIn(Idle, Person)).Client;
        (await person.PostAsync($"/apps/{Idle}/Access/Request", null, Token)).EnsureSuccessStatusCode();
        ResponseAccessRequest request = Assert.Single((await owner.GetFromJsonAsync<List<ResponseAccessRequest>>($"/apps/{Idle}/Requests", Token))!);

        using HttpResponseMessage response = isApproved
            ? await owner.PostAsJsonAsync($"/apps/{Idle}/Requests/{request.UserID}/Approve", new RequestRoleAssign { RoleID = await factory.RoleID(Idle, "User") }, Token)
            : await owner.DeleteAsync($"/apps/{Idle}/Requests/{request.UserID}", Token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        ResponseAccess access = await person.Access(Idle);
        Assert.Equal((isApproved, false), (access.HasAccess, access.IsRequested));
        Assert.Equal(isApproved ? 1 : 0, factory.Mail.SentList.Count);
        if (!isApproved) (await person.PostAsync($"/apps/{Idle}/Access/Request", null, Token)).EnsureSuccessStatusCode();
        Assert.Equal(!isApproved, (await person.Access(Idle)).IsRequested);
    }

    [Fact]
    public async Task DeleteData_CallsTheService_AndLeavesTheList()
    {
        (AccountsApiFactory factory, HttpClient manager) = await Start();
        using AccountsApiFactory _ = factory;
        Guid person = await factory.UserID(Person);
        (await manager.PutRole(Music, person, null)).EnsureSuccessStatusCode();

        using HttpResponseMessage response = await manager.DeleteAsync($"/apps/{Music}/Users/{person}/Data", Token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var call = Assert.Single(factory.Apps.RequestList);
        Assert.Equal((HttpMethod.Delete, new Uri($"https://music.example.com/AccountData/{person}"), AccountsApiFactory.MediaPlayerSecret), call);
        Assert.DoesNotContain(await manager.Users(Music), x => x.ID == person);
    }

    [Fact]
    public async Task DeleteData_WhenTheServiceFails_IsNotReportedDone()
    {
        (AccountsApiFactory factory, HttpClient manager) = await Start();
        using AccountsApiFactory _ = factory;
        Guid person = await factory.UserID(Person);
        (await manager.PutRole(Music, person, null)).EnsureSuccessStatusCode();
        factory.Apps.Answer = HttpStatusCode.InternalServerError;

        using HttpResponseMessage response = await manager.DeleteAsync($"/apps/{Music}/Users/{person}/Data", Token);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Contains(await manager.Users(Music), x => x.ID == person);
    }

    [Fact]
    public async Task DeleteData_WhileTheyHaveARole_IsRefused()
    {
        (AccountsApiFactory factory, HttpClient manager) = await Start();
        using AccountsApiFactory _ = factory;

        using HttpResponseMessage response = await manager.DeleteAsync($"/apps/{Music}/Users/{await factory.UserID(Person)}/Data", Token);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(factory.Apps.RequestList);
    }
}
