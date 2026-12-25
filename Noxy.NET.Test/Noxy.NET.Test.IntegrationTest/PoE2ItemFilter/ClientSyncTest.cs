using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Shared.Interfaces;
using Noxy.NET.Test.Accounts;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The app's own client against the real server.
public class ClientSyncTest : IDisposable
{
    private const string Address = "http://localhost";

    private readonly FilterApiFactory _factory = new();
    private readonly List<string> _folderList = [];

    private const string Owner = "owner@example.com";
    private const string Guest = "guest@example.com";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task Open() => _factory.Accounts.SetMode(FilterApiFactory.App, RegistrationModeEnum.Open);

    public void Dispose()
    {
        _factory.Dispose();
        foreach (string folder in _folderList.Where(Directory.Exists)) Directory.Delete(folder, true);
    }

    private sealed class Catalog : IBaseTypeCatalog
    {
        public GameData Data { get; } = new([], []);
    }

    private sealed class Storage : IAccountStorage
    {
        private AccountData? _data;

        public Task<AccountData?> Read() => Task.FromResult(_data);

        public Task Write(AccountData data)
        {
            _data = data;
            return Task.CompletedTask;
        }
    }

    // One install of the app: its own folder and its own saved session.
    private (ServerAccountClient Account, LibraryStoreSwitch Library, LibraryStore Local, Storage Saved) Install()
    {
        string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _folderList.Add(folder);
        Catalog catalog = new();
        Storage saved = new();
        LibraryStore local = new(folder, new FilterStore(folder, catalog), catalog);
        ServerAccountClient account = new(_factory.CreateAppClient(), saved, new ClosedGoogle());

        LibraryItemCodec items = new(catalog);

        return (account, new(local, account, saved, items, new(folder), new(items)), local, saved);
    }

    private static Library Sample()
    {
        FilterColor red = new() { Name = "Red", Red = 255, Green = 0, Blue = 0 };
        LibraryGroup group = new() { Name = "G", BlockIDList = [FilterBlock.Default.ID] };

        return new Library().WithColor(FilterColorTypeEnum.Text, red).WithBlock(FilterBlock.Default).WithGroup(group).WithFilter(new() { Name = "F", GroupRefList = [new() { GroupID = group.ID }] });
    }

    [Fact]
    public async Task Upload_Edit_SignOut_ThenAFreshInstall_SeesTheLibrary()
    {
        var first = Install();
        await first.Local.Write(Sample());
        await Open();

        await first.Account.SignUp(Address, Owner, FilterApiFactory.Password, null);
        await first.Library.Link(true);
        Library library = await first.Library.Read();
        await first.Library.Write(library.WithFilter(library.FilterList[0].ID, x => x with { Name = "Renamed" }));
        await first.Account.SignOut();

        var second = Install();
        await second.Account.SignIn(Address, Owner, FilterApiFactory.Password);
        await second.Library.Link(false);
        Library read = await second.Library.Read();

        Assert.Equal(["Renamed"], read.FilterList.Select(x => x.Name));
        Assert.Single(read.GroupList);
        Assert.Single(read.BlockList);
        Assert.Single(read.GetColorList(FilterColorTypeEnum.Text));
        Assert.Null((await first.Saved.Read())!.RefreshToken);
    }

    [Fact]
    public async Task AnExpiredAccessToken_IsRefreshed()
    {
        var install = Install();
        await Open();
        await install.Account.SignUp(Address, Owner, FilterApiFactory.Password, null);
        string before = (await install.Saved.Read())!.RefreshToken!;

        // A new client has no access token in memory, only the saved refresh token.
        ServerAccountClient later = new(_factory.CreateAppClient(), install.Saved, new ClosedGoogle());
        await later.Read();

        Assert.NotEqual(before, (await install.Saved.Read())!.RefreshToken);
    }

    [Fact]
    public async Task WrongPassword_SaysSo()
    {
        var install = Install();

        RemoteException exception = await Assert.ThrowsAsync<RemoteException>(() => install.Account.SignIn(Address, "nobody@example.com", FilterApiFactory.Password));

        Assert.NotEmpty(exception.Message);
        Assert.Null((await install.Saved.Read())?.RefreshToken);
    }

    [Theory]
    [InlineData("not an address")]
    [InlineData("ftp://server")]
    public async Task ABadAddress_SaysSo(string address)
    {
        await Assert.ThrowsAsync<RemoteException>(() => Install().Account.SignIn(address, "a@example.com", FilterApiFactory.Password));
    }

    // An administrator invites through the login server; whoever has no role there has nothing here until they redeem the code.
    [Fact]
    public async Task WithoutAccess_ACodeFromAnAdministratorLetsOneIn()
    {
        await Open();
        var owner = Install();
        (await _factory.Accounts.Owner(FilterApiFactory.App)).Dispose();
        await owner.Account.SignIn(Address, AccountsApiFactory.OwnerEmail, FilterApiFactory.Password);
        await _factory.Accounts.SetMode(FilterApiFactory.App, RegistrationModeEnum.InviteOnly);
        var guest = Install();
        await _factory.Accounts.SetMode(AccountsApiFactory.IdleGame, RegistrationModeEnum.Open);
        (await _factory.Accounts.SignUp(AccountsApiFactory.IdleGame, Guest, null)).Client.Dispose();
        await guest.Account.SignIn(Address, Guest, FilterApiFactory.Password);
        Assert.False((await guest.Account.GetAccess()).HasAccess);
        RemoteException refused = await Assert.ThrowsAsync<RemoteException>(() => guest.Account.Read());

        await guest.Account.RequestAccess();
        Assert.True((await guest.Account.GetAccess()).IsRequested);

        ResponseInviteCreated invite = await owner.Account.CreateInvite("x@example.com", 60);
        await owner.Account.RevokeInvite(invite.ID);
        Assert.Contains((await owner.Account.GetInviteList())!, x => x is { Status: InviteStatusEnum.Revoked });
        Assert.Equal("You have no access to this app.", refused.Message);
    }

    [Fact]
    public async Task Publish_ReadByAnotherClient_AndAStaleRepublishSaysWhy()
    {
        var owner = Install();
        await Open();
        await owner.Account.SignUp(Address, Owner, FilterApiFactory.Password, null);
        var guest = Install();
        await guest.Account.SignUp(Address, Guest, FilterApiFactory.Password, null);

        PackageCodec codec = new(new Catalog());
        FilterBlock block = FilterBlock.Default;
        Library library = new Library().WithBlock(block).WithGroup(new() { Name = "G", BlockIDList = [block.ID] });
        Guid groupID = library.GroupList[0].ID;
        string json = codec.Write(library.ClosureOf(LibraryItemKindEnum.Group, groupID).Export);
        PublicationPublish publish = new(null, 0, LibraryItemKindEnum.Group, groupID, "G", json);

        Assert.Null(await owner.Account.GetPublisherName());
        await owner.Account.SetPublisherName("Kim");
        PublicationInfo mine = await owner.Account.Publish(publish);
        PublicationVersion read = await guest.Account.ReadVersion(mine.ID, 1);
        await owner.Account.Publish(publish with { PublicationID = mine.ID, BaseVersion = 1 });
        RemoteException stale = await Assert.ThrowsAsync<RemoteException>(() => owner.Account.Publish(publish with { PublicationID = mine.ID, BaseVersion = 1 }));
        IReadOnlyList<PublicationInfo> list = await guest.Account.ReadPublicationList([.. Enumerable.Range(0, 600).Select(_ => Guid.NewGuid()), mine.ID]);
        await owner.Account.Unpublish(mine.ID);

        Assert.Equal("Kim", await owner.Account.GetPublisherName());
        Assert.Equal(json, read.Json);
        Assert.Equal("This was published from another device. Sync and try again.", stale.Message);
        Assert.Equal(2, Assert.Single(list).LatestVersion);
        RemoteException gone = await Assert.ThrowsAsync<RemoteException>(() => guest.Account.ReadPublication(mine.ID));
        Assert.Equal("This publication is not available.", gone.Message);
    }

    // These tests sign in with a password.
    private sealed class ClosedGoogle : IGoogleSignInService
    {
        public Task<string?> GetIdToken(CancellationToken cancellationToken) => Task.FromResult<string?>(null);
    }
}
