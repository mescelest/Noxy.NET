using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Shared.UI.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;
using PresentationTexts = Noxy.NET.PoE2ItemFilter.Presentation.Resources.PresentationTexts;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class PublicationSearchTest
{
    private static readonly FilterBlock Block = new() { Name = "B" };
    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [Block.ID] };
    private static readonly PublicationSearch Query = new("g", null, false, 0);

    private readonly FakePublicationRemote _remote = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly PackageCodec _codec = new(new FakeBaseTypeCatalog(SampleGameData.Seed));
    private readonly FakeState<PublicationSearchState> _state = new(new PublicationSearchState());

    private readonly FakeState<LibraryState> _library = new(new LibraryState());
    private readonly ToastService _toasts = new(TimeProvider.System);

    private PublicationSearchEffects Effects => new(_remote, _codec, _state, _library, _toasts);

    // The publication opened on the search page, one of the user's own unless not.
    private OpenedPublication Open(bool isOwner)
    {
        PublicationInfo info = Info() with { IsOwner = isOwner };
        LibraryExport export = new Library().WithBlock(Block).WithGroup(Group).ClosureOf(LibraryItemKindEnum.Group, Group.ID).Export;
        OpenedPublication opened = new(info, new(info.ID, 1, DateTimeOffset.UnixEpoch, info.Kind, info.RootID, export), "h");
        _state.Set(new() { OpeningID = info.ID, Opened = opened });

        return opened;
    }

    [Fact]
    public async Task Copy_AsksForACopy_AndSaysSo()
    {
        OpenedPublication opened = Open(false);

        await Effects.HandleCopy(new(opened.Info.ID), _dispatcher);

        Assert.Same(opened.Package, Assert.Single(_dispatcher.DispatchedList.OfType<CopiedAction>()).Package);
        Assert.Single(_toasts.GetVisibleList());
    }

    [Fact]
    public async Task GetBack_NothingHere_RestoresAtOnce()
    {
        OpenedPublication opened = Open(true);

        await Effects.HandleGetBack(new(opened.Info.ID), _dispatcher);

        Assert.Same(opened.Package, Assert.Single(_dispatcher.DispatchedList.OfType<RestoredAction>()).Package);
        Assert.Empty(_dispatcher.DispatchedList.OfType<RestorePreviewedAction>());
        Assert.Equal([opened.Info], Assert.Single(_dispatcher.DispatchedList.OfType<PublicationCheckedAction>()).List);
    }

    [Fact]
    public async Task GetBack_Differs_ShowsTheDifferenceFirst()
    {
        OpenedPublication opened = Open(true);
        _library.Set(new() { Library = new Library().WithBlock(Block with { Name = "Mine now" }).WithGroup(Group) });

        await Effects.HandleGetBack(new(opened.Info.ID), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList.OfType<RestoredAction>());
        LibraryDiffEntry entry = Assert.Single(Assert.Single(_dispatcher.DispatchedList.OfType<RestorePreviewedAction>()).Preview.EntryList);
        Assert.Equal((Block.ID, DiffChangeEnum.Changed), (entry.Key.ID, entry.Change));
    }

    [Fact]
    public async Task GetBack_TheSame_JustLinks()
    {
        OpenedPublication opened = Open(true);
        _library.Set(new() { Library = new Library().WithBlock(Block).WithGroup(Group) });

        await Effects.HandleGetBack(new(opened.Info.ID), _dispatcher);

        Assert.Single(_dispatcher.DispatchedList.OfType<RestoredAction>());
        Assert.Empty(_dispatcher.DispatchedList.OfType<RestorePreviewedAction>());
    }

    [Fact]
    public async Task GetBack_NotYours_SaysSo()
    {
        OpenedPublication opened = Open(false);

        await Effects.HandleGetBack(new(opened.Info.ID), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList);
        Assert.Equal(PresentationTexts.ThisIsNotYourPublication, Assert.Single(_toasts.GetVisibleList()).Message);
    }

    [Fact]
    public async Task AcceptRestore_RestoresWhatWasShown()
    {
        OpenedPublication opened = Open(true);
        _state.Set(_state.Value with { Restore = new(opened.Package, opened.Hash, []) });

        await Effects.HandleAcceptRestore(new(), _dispatcher);

        Assert.Same(opened.Package, Assert.Single(_dispatcher.DispatchedList.OfType<RestoredAction>()).Package);
    }

    [Fact]
    public void Copied_AndRestored_ChangeTheLibrary()
    {
        OpenedPublication opened = Open(true);

        LibraryState copied = LibraryReducers.ReduceCopied(new() { Library = new Library() }, new(opened.Package));
        LibraryState restored = LibraryReducers.ReduceRestored(new() { Library = new Library() }, new(opened.Package, "h"));

        Assert.Empty(copied.Library.LinkList);
        Assert.NotEqual(Group.ID, Assert.Single(copied.Library.GroupList).ID);
        Assert.Equal(Group.ID, Assert.Single(restored.Library.GroupList).ID);
        Assert.Equal(PublicationRoleEnum.Owner, Assert.Single(restored.Library.LinkList).Role);
    }

    private static PublicationInfo Info(string name = "G") => new(Guid.NewGuid(), LibraryItemKindEnum.Group, Group.ID, name, "Sam", 1, DateTimeOffset.UnixEpoch, false, false);

    private static PublicationSearchState Asked(PublicationSearchState state, PublicationSearch search) => PublicationSearchReducers.ReduceSearch(state, new(search));

    private static PublicationSearchState Answered(PublicationSearchState state, int number, bool hasMore, params PublicationInfo[] list)
    {
        return PublicationSearchReducers.ReduceSearched(state, new(number, new(list, hasMore)));
    }

    private PublicationInfo Serve(string? json = null)
    {
        PublicationInfo info = Info();
        _remote.InfoList.Add(info);
        LibraryExport export = new Library().WithBlock(Block).WithGroup(Group).ClosureOf(LibraryItemKindEnum.Group, Group.ID).Export;
        _remote.VersionList.Add(new(info.ID, 1, DateTimeOffset.UnixEpoch, json ?? _codec.Write(export)));

        return info;
    }

    [Fact]
    public void Searched_PageZeroReplaces_LaterPagesAppend()
    {
        PublicationInfo first = Info("a"), second = Info("b"), third = Info("c");

        PublicationSearchState state = Answered(Asked(new(), Query), 1, true, first);
        state = Answered(Asked(state, Query with { Page = 1 }), 2, false, second);
        Assert.Equal([first, second], state.List);
        Assert.False(state.HasMore);

        state = Answered(Asked(state, Query), 3, false, third);
        Assert.Equal([third], state.List);
    }

    [Fact]
    public void Searched_AnAnswerToAnEarlierSearch_IsDropped()
    {
        PublicationInfo newer = Info("new");
        PublicationSearchState state = Asked(Asked(new(), Query), Query with { Text = "gr" });

        state = Answered(state, 2, false, newer);
        state = Answered(state, 1, true, Info("old"));
        state = PublicationSearchReducers.ReduceSearchFailed(state, new(1, "late"));

        Assert.Equal([newer], state.List);
        Assert.Null(state.Problem);
        Assert.False(state.IsSearching);
    }

    [Fact]
    public async Task Search_SendsTheQuery_AndAnswersWithItsNumber()
    {
        _state.Set(Asked(new(), Query));
        _remote.SearchResult = new([Info()], true);

        await Effects.HandleSearch(new(Query), _dispatcher);

        Assert.Equal([Query], _remote.SearchList);
        SearchedAction done = Assert.Single(_dispatcher.DispatchedList.OfType<SearchedAction>());
        Assert.Equal((1, true), (done.Number, done.Result.HasMore));
    }

    [Fact]
    public async Task Search_Unreachable_SaysWhy()
    {
        _state.Set(Asked(new(), Query));
        _remote.IsUnreachable = true;

        await Effects.HandleSearch(new(Query), _dispatcher);

        Assert.Equal("The server could not be reached.", Assert.Single(_dispatcher.DispatchedList.OfType<SearchFailedAction>()).Message);
    }

    [Fact]
    public async Task Open_ReadsTheLatestPackage()
    {
        PublicationInfo info = Serve();

        await Effects.HandleOpen(new(info.ID), _dispatcher);

        OpenedPublication opened = Assert.Single(_dispatcher.DispatchedList.OfType<PublicationOpenedAction>()).Opened;
        Assert.Equal((info, Group.ID), (opened.Info, opened.Package.RootID));
        Assert.Equal(_codec.HashOf(opened.Package.Export), opened.Hash);
    }

    [Fact]
    public async Task Open_Unpublished_SaysItIsNotAvailable()
    {
        _remote.IsUnreachable = true;
        Guid id = Guid.NewGuid();

        await Effects.HandleOpen(new(id), _dispatcher);

        OpenFailedAction failed = Assert.Single(_dispatcher.DispatchedList.OfType<OpenFailedAction>());
        Assert.Equal(id, failed.ID);
        Assert.Empty(_dispatcher.DispatchedList.OfType<PublicationOpenedAction>());
    }

    [Fact]
    public async Task Open_AnInvalidPackage_SaysSo()
    {
        PublicationInfo info = Serve("nonsense");

        await Effects.HandleOpen(new(info.ID), _dispatcher);

        Assert.Equal(PresentationTexts.TheServerSentAPackageThe, Assert.Single(_dispatcher.DispatchedList.OfType<OpenFailedAction>()).Message);
    }

    [Fact]
    public void Opened_AfterAnotherWasAskedFor_IsDropped()
    {
        PublicationInfo info = Info();
        OpenedPublication opened = new(info, new(info.ID, 1, DateTimeOffset.UnixEpoch, info.Kind, info.RootID, new()), "h");
        PublicationSearchState state = PublicationSearchReducers.ReduceOpen(new(), new(info.ID));
        state = PublicationSearchReducers.ReduceOpen(state, new(Guid.NewGuid()));

        Assert.Null(PublicationSearchReducers.ReduceOpened(state, new(opened)).Opened);
        Assert.Null(PublicationSearchReducers.ReduceOpenFailed(state, new(info.ID, "late")).Problem);
    }

    [Fact]
    public void AnotherAccountOrSignedOut_ClearsEverything()
    {
        PublicationSearchState signedIn = PublicationSearchReducers.ReduceAccountLoaded(new(), new(new("http://server", "a@example.com", "token", true, 0)));
        PublicationSearchState state = Answered(Asked(signedIn, Query), 1, true, Info());

        PublicationSearchState empty = PublicationSearchReducers.ReduceAccountLoaded(state, new(null));
        PublicationSearchState other = PublicationSearchReducers.ReduceAccountLoaded(state, new(new("http://server", "b@example.com", "token", true, 0)));

        Assert.Empty(empty.List);
        Assert.Empty(other.List);
        // An answer still on its way to the account that left must not show up.
        Assert.Empty(Answered(empty, 1, false, Info()).List);
    }

    [Fact]
    public void SameAccountReadAgain_KeepsIt()
    {
        AccountLoadedAction account = new(new("http://server", "a@example.com", "token", true, 0));
        PublicationSearchState state = Answered(Asked(PublicationSearchReducers.ReduceAccountLoaded(new(), account), Query), 1, true, Info());

        Assert.Same(state, PublicationSearchReducers.ReduceAccountLoaded(state, account));
    }

    private async Task<IReadOnlyList<LibraryDiffEntry>> PreviewOfGetBack(Library library)
    {
        OpenedPublication opened = Open(true);
        _library.Set(new() { Library = library });

        await Effects.HandleGetBack(new(opened.Info.ID), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList.OfType<RestoredAction>());
        return Assert.Single(_dispatcher.DispatchedList.OfType<RestorePreviewedAction>()).Preview.EntryList;
    }

    [Fact]
    public async Task GetBack_AnEditedItemInTheTrash_ShowsWhatWouldBeLost()
    {
        Library library = new Library().WithBlock(Block with { Name = "Edited" }).WithGroup(Group).WithoutBlock(Block.ID);

        IReadOnlyList<LibraryDiffEntry> list = await PreviewOfGetBack(library);

        LibraryDiffEntry entry = Assert.Single(list, x => x.Key.ID == Block.ID);
        Assert.Equal(DiffChangeEnum.Changed, entry.Change);
        Assert.Contains(entry.LineList, x => x.Text.Contains("Edited"));
    }

    [Fact]
    public async Task GetBack_AnItemInTheTrash_NamesYourOwnListsThatGetItBack()
    {
        LibraryGroup own = new() { Name = "Own", BlockIDList = [Block.ID] };
        Library library = new Library().WithBlock(Block).WithGroup(Group).WithGroup(own).WithoutBlock(Block.ID);

        IReadOnlyList<LibraryDiffEntry> list = await PreviewOfGetBack(library);

        LibraryDiffEntry entry = Assert.Single(list, x => x.Key.ID == own.ID);
        Assert.Equal([new(DiffChangeEnum.Added, "B")], entry.LineList);
    }

    [Fact]
    public async Task GetBack_NamesWhatYouAddedYourself()
    {
        FilterBlock added = new() { Name = "New block" };
        Library library = new Library().WithBlock(Block).WithBlock(added).WithGroup(Group.WithBlockAdded(added.ID));

        IReadOnlyList<LibraryDiffEntry> list = await PreviewOfGetBack(library);

        Assert.Equal([new(DiffChangeEnum.Removed, "New block")], Assert.Single(list).LineList);
    }

    [Fact]
    public void SearchFailed_ALaterPage_IsAskedForAgain()
    {
        PublicationSearchState state = Answered(Asked(new(), Query), 1, true, Info());
        state = PublicationSearchReducers.ReduceSearchFailed(Asked(state, Query with { Page = 1 }), new(2, "no"));

        Assert.Equal(0, state.Search.Page);
        Assert.Single(state.List);
    }
}
