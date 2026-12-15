using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class LibraryStoreSwitchTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private readonly FakeBaseTypeCatalog _catalog = new(SampleGameData.Seed);
    private readonly FakeLibraryRemote _remote = new();
    private readonly FakeAccountStorage _account = new();
    private readonly List<string?> _reportList = [];
    private readonly LibraryStore _local;
    private readonly LibraryItemCodec _codec;

    public LibraryStoreSwitchTest()
    {
        _local = new(_folder, new FilterStore(_folder, _catalog), _catalog);
        _codec = new(_catalog);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private static Library Named(params string[] nameList) => nameList.Aggregate(new Library(), (library, name) => library.WithFilter(new() { Name = name }));

    private static IEnumerable<string> Names(Library library) => library.FilterList.Select(x => x.Name).Order();

    private void SignedIn(bool isLinked = true) => _account.Data = new("http://server", "me@example.com", "token", isLinked, -1);

    // A new one is a new start of the app: nothing is remembered but what is on disk.
    private LibraryStoreSwitch Create()
    {
        LibraryStoreSwitch store = new(_local, _remote, _account, _codec);
        store.Reported += _reportList.Add;
        return store;
    }

    private string[] Copies() => Directory.GetFiles(_folder, "library.before-sync*.json");

    [Fact]
    public async Task ALostCacheFile_NeverDeletesTheServersLibrary()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("A"))]);
        await Create().Read();
        File.Delete(Path.Combine(_folder, "library.json"));

        Library read = await Create().Read();

        Assert.Equal(["A"], Names(read));
        Assert.DoesNotContain(_remote.ItemList, x => x.IsDeleted);
    }

    [Fact]
    public async Task EditedOffline_ServerMoved_TheServerWins_AndTheEditsAreKeptInACopy()
    {
        SignedIn();
        LibraryStoreSwitch store = Create();
        await store.Read();
        _remote.IsDown = true;
        await store.Write(Named("Offline"));
        _remote.IsDown = false;
        _remote.Put([.. _codec.ToItems(Named("Other"))]);

        Library read = await Create().Read();

        Assert.Equal(["Other"], Names(read));
        Assert.Contains("Offline", File.ReadAllText(Assert.Single(Copies())));
        Assert.NotNull(_reportList[^1]);
    }

    [Fact]
    public async Task SignedOut_NeverCallsTheServer()
    {
        LibraryStoreSwitch store = Create();

        await store.Write(Named("A"));

        Assert.Equal(["A"], Names(await store.Read()));
        Assert.Equal(0, _remote.CallCount);
    }

    [Fact]
    public async Task SignedIn_ButNotYetLinked_StaysLocal()
    {
        SignedIn(isLinked: false);

        await Create().Write(Named("A"));

        Assert.Equal(0, _remote.CallCount);
    }

    [Fact]
    public async Task SignedIn_Read_GivesTheServersLibrary_AndWritesTheCache()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("Server"))]);
        await _local.Write(Named("Local"));

        Library read = await Create().Read();

        Assert.Equal(["Server"], Names(read));
        Assert.Equal(["Server"], Names(await _local.Read()));
        Assert.Single(Copies());
    }

    [Fact]
    public async Task SignedIn_Write_SendsTheChanges_IncludingDeletes()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("A", "B"))]);
        LibraryStoreSwitch store = Create();
        Library library = await store.Read();

        await store.Write(library.WithoutFilter(library.FilterList.Single(x => x.Name == "A").ID));

        Assert.Equal(1, _remote.ItemList.Count(x => x.IsDeleted));
        Assert.Equal(["B"], Names(await Create().Read()));
        Assert.Null(_reportList[^1]);
    }

    [Fact]
    public async Task ServerDown_Write_KeepsTheCache_AndSaysItDidNotReachTheServer()
    {
        SignedIn();
        LibraryStoreSwitch store = Create();
        await store.Read();
        _remote.IsDown = true;

        await store.Write(Named("A"));

        Assert.Equal(["A"], Names(await _local.Read()));
        Assert.NotNull(_reportList[^1]);
        Assert.Empty(_remote.ItemList);
    }

    [Fact]
    public async Task EditedOffline_ServerUnmoved_TheEditsAreSentAtTheNextStart()
    {
        SignedIn();
        LibraryStoreSwitch store = Create();
        await store.Read();
        _remote.IsDown = true;
        await store.Write(Named("Offline"));
        Assert.Equal(["Offline"], Names(await Create().Read()));
        _remote.IsDown = false;

        Library read = await Create().Read();

        Assert.Equal(["Offline"], Names(read));
        Assert.Equal(["Offline"], Names(_codec.FromItems(_remote.ItemList)));
        Assert.Null(_reportList[^1]);
    }

    [Fact]
    public async Task ServerMovedElsewhere_Write_IsRefused_AndSaid()
    {
        SignedIn();
        LibraryStoreSwitch store = Create();
        await store.Read();
        _remote.Put([.. _codec.ToItems(Named("Other"))]);

        await store.Write(Named("Mine"));

        Assert.Equal(["Other"], Names(_codec.FromItems(_remote.ItemList)));
        Assert.Equal(["Mine"], Names(await _local.Read()));
        Assert.NotNull(_reportList[^1]);
    }

    [Fact]
    public async Task SignOut_KeepsTheLocalCopy()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("A"))]);
        LibraryStoreSwitch store = Create();
        await store.Read();

        _account.Data = _account.Data! with { RefreshToken = null, IsLinked = false };

        Assert.Equal(["A"], Names(await store.Read()));
    }

    [Fact]
    public async Task Count_GivesBothSides()
    {
        SignedIn(isLinked: false);
        _remote.Put([.. _codec.ToItems(Named("S"))]);
        await _local.Write(Named("A", "B"));

        Assert.Equal(new(2, 1), await Create().Count());
    }

    [Theory]
    [InlineData(true, new[] { "Mine", "Server" })]
    [InlineData(false, new[] { "Server" })]
    public async Task Link_AddsMine_OnlyWhenAsked(bool isAddingMine, string[] expected)
    {
        SignedIn(isLinked: false);
        _remote.Put([.. _codec.ToItems(Named("Server"))]);
        await _local.Write(Named("Mine"));
        LibraryStoreSwitch store = Create();

        await store.Link(isAddingMine);

        Assert.True(_account.Data!.IsLinked);
        Assert.Equal(expected, Names(await store.Read()));
    }
}
