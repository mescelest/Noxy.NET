using Noxy.NET.Accounts.Presentation.Models;
using Noxy.NET.Accounts.Presentation.Services;
using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Test.Accounts;

public class TabServiceTest
{
    private const string Music = $"{AdminClientFixture.Server}/apps/{AccountsApiFactory.MediaPlayer}";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static async Task<(AdminClientFixture Fixture, TabService Tabs)> Start()
    {
        AdminClientFixture fixture = new();
        await fixture.Factory.Owner(AccountsApiFactory.MediaPlayer);
        TabService tabs = fixture.Tabs();
        await tabs.SignIn(tabs.Active, Music, AccountsApiFactory.OwnerEmail, AccountsApiFactory.Password);

        return (fixture, tabs);
    }

    [Fact]
    public async Task SignIn_SavesTheTab_AndRestoreReopensItSignedIn()
    {
        (AdminClientFixture fixture, TabService tabs) = await Start();
        using AdminClientFixture owned = fixture;
        tabs.Add(); // a tab that never signed in is not kept

        TabService again = fixture.Tabs();
        await again.Restore();

        AdminTab tab = Assert.Single(again.Tabs);
        Assert.Equal((true, "localhost/apps/mediaplayer", Music, false), (tab.IsSignedIn, tab.Label, tab.Address, tab.IsAccounts));
    }

    [Fact]
    public async Task Close_SignsOutOnTheServer_AndForgetsTheTab()
    {
        (AdminClientFixture fixture, TabService tabs) = await Start();
        using AdminClientFixture owned = fixture;
        int live = await fixture.Factory.Query(x => x.RefreshToken.CountAsync(t => t.TimeRevoked == null, Token));

        await tabs.Close(tabs.Active.ID);

        Assert.Equal(live - 1, await fixture.Factory.Query(x => x.RefreshToken.CountAsync(t => t.TimeRevoked == null, Token)));
        Assert.Empty(fixture.Secrets.ValueMap);
        Assert.Null(Assert.Single(tabs.Tabs).Address);
    }

    [Fact]
    public async Task TwoTabs_OfOneServer_AreSeparate()
    {
        (AdminClientFixture fixture, TabService tabs) = await Start();
        using AdminClientFixture owned = fixture;
        AdminTab first = tabs.Active;
        tabs.Add();
        await tabs.SignIn(tabs.Active, Music, AccountsApiFactory.OwnerEmail, AccountsApiFactory.Password);

        await tabs.Close(tabs.Active.ID);

        Assert.Same(first, tabs.Active);
        Assert.True((await first.Client!.GetAccess()).IsOwner);
    }

    [Fact]
    public async Task ASessionEndedElsewhere_SignsThatTabOut()
    {
        (AdminClientFixture fixture, TabService tabs) = await Start();
        using AdminClientFixture owned = fixture;
        await fixture.Factory.Query(x => x.RefreshToken.ExecuteUpdateAsync(s => s.SetProperty(t => t.TimeRevoked, DateTime.UtcNow), Token));

        Assert.False(await tabs.Active.Session!.Refresh());

        Assert.False(tabs.Active.IsSignedIn);
        Assert.Equal(Music, tabs.Active.Address);
    }

    [Fact]
    public async Task NothingAtTheAddress_SaysSo()
    {
        using AdminClientFixture fixture = new();
        TabService tabs = fixture.Tabs();

        ApiException exception = await Assert.ThrowsAsync<ApiException>(() => tabs.SignIn(tabs.Active, $"{AdminClientFixture.Server}/nowhere", "a@example.com", "x"));

        Assert.Contains("No Noxy service", exception.Title);
    }
}
