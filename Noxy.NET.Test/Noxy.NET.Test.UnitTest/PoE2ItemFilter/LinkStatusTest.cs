using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class LinkStatusTest
{
    private static readonly LibraryGroup Group = new() { Name = "G" };

    private readonly PackageCodec _codec = new(new FakeBaseTypeCatalog(SampleGameData.Seed));

    private Library Linked(PublicationRoleEnum role)
    {
        Library library = new Library().WithGroup(Group);

        return library.WithLink(new()
        {
            PublicationID = Group.ID,
            Role = role,
            Version = 1,
            RootKind = LibraryItemKindEnum.Group,
            RootID = Group.ID,
            ItemList = [new(LibraryItemKindEnum.Group, Group.ID)],
            Hash = _codec.HashOf(library.ClosureOf(LibraryItemKindEnum.Group, Group.ID).Export)
        });
    }

    private static PublicationState Checked(int? latestVersion, bool isWithdrawn = false)
    {
        PublicationState state = new() { CheckedIDSet = [Group.ID] };
        if (latestVersion is not { } version) return state;

        return state with { InfoByID = state.InfoByID.SetItem(Group.ID, new(Group.ID, LibraryItemKindEnum.Group, Group.ID, "G", "Kim", version, DateTimeOffset.UnixEpoch, false, isWithdrawn)) };
    }

    private LinkStatusEnum StatusOf(Library library, PublicationState state) => LinkStatus.Of(library, LibraryItemKindEnum.Group, Group.ID, state, _codec).Status;

    [Fact]
    public void WithoutALink_IsNone() => Assert.Equal(LinkStatusEnum.None, StatusOf(new Library().WithGroup(Group), new()));

    [Fact]
    public void AnOwnUnchangedItem_IsPublished() => Assert.Equal(LinkStatusEnum.Published, StatusOf(Linked(PublicationRoleEnum.Owner), new()));

    [Fact]
    public void AnOwnChangedItem_HasUnpublishedChanges()
    {
        Library library = Linked(PublicationRoleEnum.Owner).WithGroup(Group.ID, x => x with { Name = "Other" });

        Assert.Equal(LinkStatusEnum.UnpublishedChanges, StatusOf(library, new()));
    }

    [Fact]
    public void AnOwnWithdrawnItem_IsUnpublished() => Assert.Equal(LinkStatusEnum.Unpublished, StatusOf(Linked(PublicationRoleEnum.Owner), Checked(1, true)));

    [Fact]
    public void ASubscription_IsSubscribed_AlsoBeforeAnyCheck()
    {
        Assert.Equal(LinkStatusEnum.Subscribed, StatusOf(Linked(PublicationRoleEnum.Subscriber), new()));
        Assert.Equal(LinkStatusEnum.Subscribed, StatusOf(Linked(PublicationRoleEnum.Subscriber), Checked(1)));
    }

    [Fact]
    public void ANewerVersion_IsAnUpdate() => Assert.Equal(LinkStatusEnum.UpdateAvailable, StatusOf(Linked(PublicationRoleEnum.Subscriber), Checked(2)));

    [Fact]
    public void GoneOrWithdrawn_IsUnavailable()
    {
        Assert.Equal(LinkStatusEnum.Unavailable, StatusOf(Linked(PublicationRoleEnum.Subscriber), Checked(null)));
        Assert.Equal(LinkStatusEnum.Unavailable, StatusOf(Linked(PublicationRoleEnum.Subscriber), Checked(1, true)));
    }
}
