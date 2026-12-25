using System.Net;
using Noxy.NET.Accounts.Presentation.Models;
using Noxy.NET.Accounts.Presentation.Services;

namespace Noxy.NET.Test.Accounts;

public class AdminClientTest
{
    private const string Person = "person@example.com";
    private const string Music = AccountsApiFactory.MediaPlayer;
    private const string Idle = AccountsApiFactory.IdleGame;

    // A person in the media player, and the owner signed in to a tab of it.
    private static async Task<(AdminClientFixture Fixture, AdminClient Client, Guid Person)> Start(string app = Music)
    {
        AdminClientFixture fixture = new();
        await fixture.Factory.SetMode(Music, RegistrationModeEnum.Open);
        await fixture.Factory.SignUp(Music, Person);
        await fixture.Factory.Owner(app);
        TabService tabs = fixture.Tabs();
        await tabs.SignIn(tabs.Active, $"{AdminClientFixture.Server}/apps/{app}", AccountsApiFactory.OwnerEmail, AccountsApiFactory.Password);

        return (fixture, tabs.Active.Client!, await fixture.Factory.UserID(Person));
    }

    [Fact]
    public async Task Users_RolesAndSettings_GoThereAndBack()
    {
        (AdminClientFixture fixture, AdminClient client, Guid person) = await Start();
        using AdminClientFixture owned = fixture;

        await client.CreateRole("Curator", AppRightEnum.Invite);
        ResponseAppRole curator = (await client.GetRoles()).Single(x => x.Name == "Curator");
        await client.SetRole(person, curator.ID);
        await client.SaveSettings(RegistrationModeEnum.InviteOnly, curator.ID);

        Assert.True((await client.GetAccess()).IsOwner);
        Assert.Equal("Curator", (await client.GetUsers()).Single(x => x.ID == person).RoleName);
        ResponseAppSettings settings = await client.GetSettings();
        Assert.Equal((RegistrationModeEnum.InviteOnly, curator.ID), (settings.Mode, settings.DefaultRoleID));

        await client.SetRole(person, null);
        await client.DeleteData(person);
        Assert.DoesNotContain(await client.GetUsers(), x => x.ID == person);
        await client.AddUser(Person, curator.ID);
        Assert.Contains(await client.GetUsers(), x => x.ID == person);
        await client.UpdateRole(curator.ID, "Keeper", AppRightEnum.None);
        Assert.Contains(await client.GetRoles(), x => x.Name == "Keeper");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Requests_AreAnswered(bool isApproved)
    {
        (AdminClientFixture fixture, AdminClient client, Guid person) = await Start(Idle);
        using AdminClientFixture owned = fixture;
        HttpClient asking = (await fixture.Factory.SignIn(Idle, Person)).Client;
        (await asking.PostAsync($"/apps/{Idle}/Access/Request", null, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
        Assert.Equal(person, Assert.Single(await client.GetRequests()).UserID);

        if (isApproved) await client.Approve(person, (await client.GetRoles()).Single(x => x.Name == "User").ID);
        else await client.Dismiss(person);

        Assert.Empty(await client.GetRequests());
        Assert.Equal(isApproved, (await asking.Access(Idle)).HasAccess);
    }

    [Fact]
    public async Task Accounts_AreBannedAndDeleted()
    {
        (AdminClientFixture fixture, AdminClient client, Guid person) = await Start("accounts");
        using AdminClientFixture owned = fixture;

        await client.Ban(person);
        Assert.True((await client.GetAccounts()).Single(x => x.ID == person).IsBanned);
        await client.Unban(person);
        Assert.False((await client.GetAccounts()).Single(x => x.ID == person).IsBanned);
        await client.DeleteAccount(person);
        Assert.DoesNotContain(await client.GetAccounts(), x => x.ID == person);
    }

    [Fact]
    public async Task Refusal_CarriesTheServersWords()
    {
        (AdminClientFixture fixture, AdminClient client, _) = await Start();
        using AdminClientFixture owned = fixture;
        await client.CreateRole("Twice", AppRightEnum.None);

        ApiException exception = await Assert.ThrowsAsync<ApiException>(() => client.CreateRole("twice", AppRightEnum.None));

        Assert.Equal((HttpStatusCode.Conflict, "There is a role with that name."), (exception.Status, exception.Title));
    }
}
