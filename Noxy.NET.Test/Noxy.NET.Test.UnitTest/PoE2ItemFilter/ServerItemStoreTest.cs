using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.ServerPersistence;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class ServerItemStoreTest : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServerLibraryStore _store;
    private readonly Guid _user = Guid.CreateVersion7();

    public ServerItemStoreTest()
    {
        _connection.Open();
        DbContextOptions<ServerDataContext> options = new DbContextOptionsBuilder<ServerDataContext>().UseSqlite(_connection).Options;
        using (ServerDataContext context = new(options)) context.Database.EnsureCreated();

        _store = new(new ContextFactory(options), TimeProvider.System);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static LibraryItem Block(Guid id, string json = "{}") => new(LibraryItemKindEnum.Block, id, json, false);

    [Fact]
    public async Task Push_BumpsTheRevision_AndStoresTheItems()
    {
        Guid id = Guid.CreateVersion7();

        PushResult result = await _store.Push(_user, 0, [Block(id, "one")], Token);
        LibrarySnapshot snapshot = await _store.Read(_user, 0, Token);

        Assert.Equal(new(true, 1), result);
        Assert.Equal(1, snapshot.Revision);
        Assert.Equal([Block(id, "one")], snapshot.ItemList);
    }

    [Fact]
    public async Task Push_StaleBaseRevision_IsRejected_AndWritesNothing()
    {
        Guid id = Guid.CreateVersion7();
        await _store.Push(_user, 0, [Block(id, "one")], Token);

        PushResult result = await _store.Push(_user, 0, [Block(id, "two"), Block(Guid.CreateVersion7())], Token);
        LibrarySnapshot snapshot = await _store.Read(_user, 0, Token);

        Assert.Equal(new(false, 1), result);
        Assert.Equal([Block(id, "one")], snapshot.ItemList);
    }

    [Fact]
    public async Task Push_Delete_KeepsTheRowAsDeleted()
    {
        Guid id = Guid.CreateVersion7();
        await _store.Push(_user, 0, [Block(id)], Token);

        await _store.Push(_user, 1, [new(LibraryItemKindEnum.Block, id, null, true)], Token);

        Assert.Equal([new(LibraryItemKindEnum.Block, id, null, true)], (await _store.Read(_user, 0, Token)).ItemList);
    }

    [Fact]
    public async Task Read_Since_ReturnsOnlyWhatChangedAfter()
    {
        Guid first = Guid.CreateVersion7(), second = Guid.CreateVersion7();
        await _store.Push(_user, 0, [Block(first)], Token);
        await _store.Push(_user, 1, [Block(second)], Token);

        Assert.Equal([second], (await _store.Read(_user, 1, Token)).ItemList.Select(x => x.ItemID));
    }

    [Fact]
    public async Task Read_ReturnsOnlyThatUsersItems()
    {
        await _store.Push(_user, 0, [Block(Guid.CreateVersion7())], Token);

        LibrarySnapshot other = await _store.Read(Guid.CreateVersion7(), 0, Token);

        Assert.Equal(0, other.Revision);
        Assert.Empty(other.ItemList);
    }

    [Fact]
    public async Task TwoUsers_SameItemID_AreSeparate()
    {
        Guid id = Guid.CreateVersion7(), second = Guid.CreateVersion7();
        await _store.Push(_user, 0, [Block(id, "mine")], Token);
        await _store.Push(second, 0, [Block(id, "theirs")], Token);

        Assert.Equal("mine", (await _store.Read(_user, 0, Token)).ItemList.Single().Json);
        Assert.Equal("theirs", (await _store.Read(second, 0, Token)).ItemList.Single().Json);
    }

    private sealed class ContextFactory(DbContextOptions<ServerDataContext> options) : IDbContextFactory<ServerDataContext>
    {
        public ServerDataContext CreateDbContext() => new(options);
    }
}
