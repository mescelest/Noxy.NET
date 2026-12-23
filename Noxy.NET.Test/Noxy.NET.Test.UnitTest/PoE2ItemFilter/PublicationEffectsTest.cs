using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Shared.UI.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class PublicationEffectsTest
{
    private static readonly FilterBlock Block = new() { Name = "B" };
    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [Block.ID] };

    private readonly FakePublicationRemote _remote = new() { PublisherName = "Kim" };
    private readonly FakeDispatcher _dispatcher = new();
    private readonly PackageCodec _codec = new(new FakeBaseTypeCatalog(SampleGameData.Seed));
    private readonly FakeState<LibraryState> _library = new(new LibraryState { Library = new Library().WithBlock(Block).WithGroup(Group) });
    private readonly FakeState<PublicationState> _publications = new(new PublicationState());
    private readonly FakeAccountStorage _account = new() { Data = new("http://server", "a@example.com", "token", true, 0) };
    private readonly ToastService _toasts = new(TimeProvider.System);

    private PublicationEffects Effects => new(_remote, _codec, _account, _library, _publications, _toasts);

    private string Problem => Assert.Single(_dispatcher.DispatchedList.OfType<PublicationFailedAction>()).Message;

    // A publication on the fake server of one group.
    private PublicationInfo Serve(LibraryGroup group, bool isOwner = false)
    {
        PublicationInfo info = new(Guid.NewGuid(), LibraryItemKindEnum.Group, group.ID, group.Name, "Sam", 1, DateTimeOffset.UnixEpoch, isOwner, false);
        _remote.InfoList.Add(info);
        LibraryExport export = new Library().WithBlock(Block).WithGroup(group).ClosureOf(LibraryItemKindEnum.Group, group.ID).Export;
        _remote.VersionList.Add(new(info.ID, 1, DateTimeOffset.UnixEpoch, _codec.Write(export)));

        return info;
    }

    [Fact]
    public async Task Publish_SendsTheClosure_AndReportsIt()
    {
        await Effects.HandlePublish(new(LibraryItemKindEnum.Group, Group.ID, null), _dispatcher);

        PublicationPublish sent = Assert.Single(_remote.PublishedList);
        Assert.Equal(("G", (Guid?)null), (sent.Name, sent.PublicationID));
        Assert.Equal([Block.ID], _codec.Read(sent.Json)!.BlockList.Select(x => x.ID));
        PublishedAction done = Assert.Single(_dispatcher.DispatchedList.OfType<PublishedAction>());
        Assert.Equal((1, Group.ID), (done.Package.Version, done.Package.RootID));
    }

    [Fact]
    public async Task Publish_WithAMissingBlock_SendsNothing_AndNamesWhatNeedsIt()
    {
        _library.Set(new() { Library = new Library().WithGroup(Group) });

        await Effects.HandlePublish(new(LibraryItemKindEnum.Group, Group.ID, null), _dispatcher);

        Assert.Empty(_remote.PublishedList);
        Assert.Contains("\"G\"", Problem);
        Assert.Contains("block", Problem);
    }

    [Fact]
    public async Task Publish_Unreachable_SaysWhy_AndPublishesNothing()
    {
        _remote.IsUnreachable = true;

        await Effects.HandlePublish(new(LibraryItemKindEnum.Group, Group.ID, null), _dispatcher);

        Assert.Equal("The server could not be reached.", Problem);
        Assert.Empty(_dispatcher.DispatchedList.OfType<PublishedAction>());
    }

    [Fact]
    public async Task Publish_ASubscribedItem_IsRefused()
    {
        _library.Set(new() { Library = SubscribedSample.Sample });

        await Effects.HandlePublish(new(LibraryItemKindEnum.Filter, SubscribedSample.TakenFilter.ID, null), _dispatcher);

        Assert.Empty(_remote.PublishedList);
        Assert.Equal("Fork it before publishing it.", Problem);
    }

    [Fact]
    public async Task Subscribe_ReadsTheLatestVersion()
    {
        PublicationInfo info = Serve(new() { Name = "Theirs", BlockIDList = [Block.ID] });
        _library.Set(new() { Library = new Library() });

        await Effects.HandleSubscribe(new(info.ID), _dispatcher);

        SubscribedAction done = Assert.Single(_dispatcher.DispatchedList.OfType<SubscribedAction>());
        Assert.Equal((info.ID, 1), (done.Package.PublicationID, done.Package.Version));
    }

    [Fact]
    public async Task Subscribe_SaysWhatWasAdded()
    {
        PublicationInfo info = Serve(Group with { ID = Guid.NewGuid() });

        await Effects.HandleSubscribe(new(info.ID), _dispatcher);

        Assert.Contains(_toasts.GetVisibleList(), x => x.Message.Contains("\"G\" was added"));
    }

    [Fact]
    public async Task Subscribe_ToYourOwn_SaysSo()
    {
        PublicationInfo info = Serve(Group, true);

        await Effects.HandleSubscribe(new(info.ID), _dispatcher);

        Assert.Equal("This is your own publication.", Problem);
        Assert.Empty(_dispatcher.DispatchedList.OfType<SubscribedAction>());
    }

    [Fact]
    public async Task Preview_ShowsWhatWouldChange()
    {
        LibraryGroup theirs = new() { Name = "Theirs", BlockIDList = [Block.ID] };
        PublicationInfo info = Serve(theirs);
        PublishedPackage old = new(info.ID, 0, DateTimeOffset.MinValue, LibraryItemKindEnum.Group, theirs.ID,
            new Library().WithBlock(Block).WithGroup(theirs with { Name = "Before" }).ClosureOf(LibraryItemKindEnum.Group, theirs.ID).Export);
        Library library = LibrarySubscription.Subscribe(new(), old, "h").Library;
        _library.Set(new() { Library = library });

        await Effects.HandlePreview(new(library.LinkList[0].ID), _dispatcher);

        UpdatePreview preview = Assert.Single(_dispatcher.DispatchedList.OfType<UpdatePreviewedAction>()).Preview;
        Assert.Equal(["Name: Before → Theirs"], Assert.Single(preview.EntryList).LineList.Select(x => x.Text));
    }

    [Fact]
    public async Task Preview_Unreachable_GivesNoPreview()
    {
        _library.Set(new() { Library = SubscribedSample.Sample });
        _remote.IsUnreachable = true;

        await Effects.HandlePreview(new(SubscribedSample.Link.ID), _dispatcher);

        Assert.Equal("The server could not be reached.", Problem);
        Assert.Empty(_dispatcher.DispatchedList.OfType<UpdatePreviewedAction>());
    }

    [Fact]
    public async Task Check_AsksForEveryLink()
    {
        _library.Set(new() { Library = SubscribedSample.Sample });

        await Effects.HandleCheck(new(), _dispatcher);

        PublicationCheckedAction done = Assert.Single(_dispatcher.DispatchedList.OfType<PublicationCheckedAction>());
        Assert.Equal([SubscribedSample.Link.PublicationID], done.AskedIDList);
        Assert.Empty(done.List);
    }

    [Fact]
    public async Task Check_Failed_MarksNothing()
    {
        _library.Set(new() { Library = SubscribedSample.Sample });
        _remote.IsUnreachable = true;

        await Effects.HandleCheck(new(), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList.OfType<PublicationCheckedAction>());
    }

    [Fact]
    public async Task Check_SignedOut_AsksNothing()
    {
        _library.Set(new() { Library = SubscribedSample.Sample });
        _account.Data = null;

        await Effects.HandleCheck(new(), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList);
    }

    [Fact]
    public async Task Unpublish_Unreachable_ShowsWhy()
    {
        _remote.IsUnreachable = true;

        await Effects.HandleUnpublish(new(Guid.NewGuid()), _dispatcher);

        Assert.Equal("The server could not be reached.", Assert.Single(_toasts.GetVisibleList()).Message);
    }

    [Fact]
    public async Task AccountReadAgain_DoesNotAskTheServerAgain()
    {
        PublicationEffects effects = Effects;
        AccountLoadedAction loaded = new(new("http://server", "a@example.com", "token", true, 0));

        await effects.HandleAccountLoaded(loaded, _dispatcher);
        await effects.HandleAccountLoaded(loaded, _dispatcher);

        Assert.Single(_dispatcher.DispatchedList.OfType<PublicationCheckAction>());
    }
}
