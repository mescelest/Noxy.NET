using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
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
    private readonly LibraryBaseStore _base;
    private IReadOnlyList<MergeConflict> _conflictList = [];

    public LibraryStoreSwitchTest()
    {
        _local = new(_folder, new FilterStore(_folder, _catalog), _catalog);
        _codec = new(_catalog);
        _base = new(_folder);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private static Library Named(params string[] nameList) => nameList.Aggregate(new Library(), (library, name) => library.WithFilter(new() { Name = name }));

    private static IEnumerable<string> Names(Library library) => library.FilterList.Select(x => x.Name).Order();

    private void SignedIn(bool isLinked = true) => _account.Data = new("http://server", "me@example.com", "token", isLinked);

    // A new one is a new start of the app: nothing is remembered but what is on disk.
    private LibraryStoreSwitch Create()
    {
        LibraryStoreSwitch store = new(_local, _remote, _account, _codec, _base, new(_codec));
        store.Reported += _reportList.Add;
        store.ConflictsFound += x => _conflictList = x;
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

    private Library Server() => _codec.FromItems(_remote.ItemList);

    // As another device would: the server's library becomes the changed one.
    private void Elsewhere(Func<Library, Library> change)
    {
        IReadOnlyList<LibraryItem> before = _codec.ToItems(Server());
        _remote.Put([.. _codec.ChangesBetween(before, _codec.ToItems(change(Server())))]);
    }

    private static Library Renamed(Library library, string from, string to) => library.WithFilter(library.FilterList.Single(x => x.Name == from).ID, x => x with { Name = to });

    // A store that has read the server's library, and then made an edit the server did not get.
    private async Task<LibraryStoreSwitch> EditedOffline(Func<Library, Library> change, params string[] nameList)
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named(nameList))]);
        LibraryStoreSwitch store = Create();
        Library library = await store.Read();
        _remote.IsDown = true;
        await store.Write(change(library));
        _remote.IsDown = false;

        return store;
    }

    [Fact]
    public async Task EditedOffline_ServerMoved_BothEditsArrive()
    {
        await EditedOffline(x => Renamed(x, "A", "Offline"), "A", "B");
        Elsewhere(x => Renamed(x, "B", "Other"));

        Library read = await Create().Read();

        Assert.Equal(["Offline", "Other"], Names(read));
        Assert.Equal(["Offline", "Other"], Names(Server()));
        Assert.Equal(["Offline", "Other"], Names(await _local.Read()));
        Assert.Empty(Copies());
    }

    [Fact]
    public async Task AConflict_ChangesNothing_AndIsReported()
    {
        LibraryStoreSwitch store = await EditedOffline(x => Renamed(x, "A", "Mine"), "A");
        Elsewhere(x => Renamed(x, "A", "Theirs"));
        long revision = _remote.Revision;
        long baseRevision = (await _base.Read())!.Revision;

        Library read = await store.Read();

        Assert.Equal(["Mine"], Names(read));
        Assert.Equal(["Mine"], Names(await _local.Read()));
        Assert.Equal(["Theirs"], Names(Server()));
        Assert.Equal((revision, baseRevision), (_remote.Revision, (await _base.Read())!.Revision));
        Assert.Single(_conflictList);
    }

    [Fact]
    public async Task AnAnswer_IsAppliedByTheNextRead()
    {
        LibraryStoreSwitch store = await EditedOffline(x => Renamed(x, "A", "Mine"), "A");
        Elsewhere(x => Renamed(x, "A", "Theirs"));
        await store.Read();

        store.Answer(new Dictionary<MergeStamp, MergeChoiceEnum> { [_conflictList[0].Stamp] = MergeChoiceEnum.Mine });
        Library read = await store.Read();

        Assert.Equal(["Mine"], Names(read));
        Assert.Equal(["Mine"], Names(Server()));
        Assert.Empty(_conflictList);
    }

    [Fact]
    public async Task APushThatFailsAfterAMerge_IsSentNextTime_WithoutAsking()
    {
        await EditedOffline(x => Renamed(x, "A", "Offline"), "A", "B");
        Elsewhere(x => Renamed(x, "B", "Other"));
        _remote.IsPushDown = true;
        Assert.Equal(["Offline", "Other"], Names(await Create().Read()));
        Assert.NotNull(_reportList[^1]);
        _remote.IsPushDown = false;

        await Create().Read();

        Assert.Equal(["Offline", "Other"], Names(Server()));
        Assert.Empty(_conflictList);
    }

    [Fact]
    public async Task ALostCopy_WithABase_NeverDeletesTheServersLibrary()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("A"))]);
        await Create().Read();
        Elsewhere(x => x.WithFilter(new() { Name = "B" }));
        File.Delete(Path.Combine(_folder, "library.json"));

        Library read = await Create().Read();

        Assert.Equal(["A", "B"], Names(read));
        Assert.Equal(["A", "B"], Names(Server()));
    }

    [Fact]
    public async Task AnotherAccountsBase_IsNotUsed()
    {
        await EditedOffline(x => Renamed(x, "A", "Offline"), "A");
        _account.Data = _account.Data! with { Email = "other@example.com" };
        long revision = _remote.Revision;

        Library read = await Create().Read();

        Assert.Equal(["A"], Names(read));
        Assert.Equal(revision, _remote.Revision);
        Assert.Single(Copies());
    }

    [Fact]
    public async Task Retry_SendsWhatIsUnsent()
    {
        LibraryStoreSwitch store = await EditedOffline(x => Renamed(x, "A", "Offline"), "A");
        Assert.True(await store.HasUnsent());

        Assert.False(await store.Retry());

        Assert.Equal(["Offline"], Names(Server()));
        Assert.False(await store.HasUnsent());
    }

    [Fact]
    public async Task Retry_SaysWhenTheServerMoved()
    {
        LibraryStoreSwitch store = await EditedOffline(x => Renamed(x, "A", "Offline"), "A");
        Elsewhere(x => x.WithFilter(new() { Name = "B" }));

        Assert.True(await store.Retry());

        Assert.Equal(["A", "B"], Names(Server()));
    }

    [Fact]
    public async Task ADeleteElsewhere_DoesNotPutItInTheTrashHere_ButKeepsTheTrash()
    {
        await EditedOffline(x => x.WithoutFilter(x.FilterList.Single(y => y.Name == "A").ID), "A", "B", "C");
        Elsewhere(x => x.WithoutFilter(x.FilterList.Single(y => y.Name == "B").ID));

        Library read = await Create().Read();

        Assert.Equal(["C"], Names(read));
        Assert.Equal("A", Assert.Single(read.TrashList).Filter!.Name);
    }

    private string PathLibrary => Path.Combine(_folder, "library.json");

    [Fact]
    public async Task ALostCopy_WhileTheServerIsDown_IsBroughtBackFromTheBase()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("A", "B"))]);
        await Create().Read();
        File.Delete(PathLibrary);
        _remote.IsDown = true;
        LibraryStoreSwitch store = Create();

        Library read = await store.Read();
        _remote.IsDown = false;
        await store.Retry();

        Assert.Equal(["A", "B"], Names(read));
        Assert.Equal(["A", "B"], Names(Server()));
    }

    [Fact]
    public async Task ALostCopy_FoundByARetry_IsReadAgain_AndNothingIsDeleted()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("A"))]);
        LibraryStoreSwitch store = Create();
        await store.Read();
        File.Delete(PathLibrary);

        Assert.True(await store.HasUnsent());
        Assert.True(await store.Retry());
        Assert.Equal(["A"], Names(Server()));
    }

    [Fact]
    public async Task ALockedLibrary_IsNeverOverwritten()
    {
        await EditedOffline(x => Renamed(x, "A", "Offline"), "A");
        string before = File.ReadAllText(PathLibrary);

        using (new FileStream(PathLibrary, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await Assert.ThrowsAsync<IOException>(() => Create().Read());
        }

        Assert.Equal(before, File.ReadAllText(PathLibrary));
    }

    [Fact]
    public async Task SigningInToTheSameAccountAgain_KeepsUnsentEdits()
    {
        LibraryStoreSwitch store = await EditedOffline(x => Renamed(x, "A", "Offline"), "A");
        _account.Data = _account.Data! with { IsLinked = false };

        await store.Link(true);
        Library read = await store.Read();

        Assert.Equal(["Offline"], Names(read));
        Assert.Equal(["Offline"], Names(Server()));
    }

    [Fact]
    public async Task LinkedWithoutABase_IsRetried_AndSaysACopyWasKept_UntilSomethingIsSent()
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("Server"))]);
        await _local.Write(Named("Mine"));
        LibraryStoreSwitch store = Create();
        Assert.True(await store.HasUnsent());
        Assert.True(await store.Retry());

        await store.Write(await store.Read());

        Assert.Single(Copies());
        Assert.NotNull(_reportList[^1]);
    }

    // The server's database is started over: the same address and email, and nothing the device saw there.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AServerStartedOver_NeverDeletesWhatIsHere(bool isSigningInAgain)
    {
        SignedIn();
        _remote.Put([.. _codec.ToItems(Named("A", "B"))]);
        await Create().Read();
        _remote.Clear();
        if (isSigningInAgain) _account.Data = _account.Data! with { IsLinked = false };

        LibraryStoreSwitch store = Create();
        if (isSigningInAgain) await store.Link(true);
        Library read = await store.Read();

        Assert.Equal(["A", "B"], Names(read));
        Assert.Equal(["A", "B"], Names(Server()));
    }
}
