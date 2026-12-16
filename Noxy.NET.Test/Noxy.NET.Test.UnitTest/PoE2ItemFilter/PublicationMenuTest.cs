using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class PublicationMenuTest
{
    private static List<string> Texts(LinkStatusEnum status, PublicationRoleEnum? role, bool isSignedIn)
    {
        LibraryLink? link = role is { } value ? new() { PublicationID = Guid.NewGuid(), Role = value } : null;

        return [.. PublicationMenu.ItemList(new(status, link), isSignedIn, _ => Task.CompletedTask).Select(x => x.Text)];
    }

    [Fact]
    public void NeverPublished_OffersPublish_OnlyWhenSignedIn()
    {
        Assert.Equal(["Publish…"], Texts(LinkStatusEnum.None, null, true));
        Assert.Empty(Texts(LinkStatusEnum.None, null, false));
    }

    [Fact]
    public void Owned_OffersWhatItsStateAllows()
    {
        Assert.Equal(["Unpublish"], Texts(LinkStatusEnum.Published, PublicationRoleEnum.Owner, true));
        Assert.Equal(["Publish changes…", "Unpublish"], Texts(LinkStatusEnum.UnpublishedChanges, PublicationRoleEnum.Owner, true));
        Assert.Equal(["Publish changes…"], Texts(LinkStatusEnum.Unpublished, PublicationRoleEnum.Owner, true));
    }

    [Fact]
    public void Subscribed_OffersForkAndRemove_AndTheUpdateWhenThereIsOne()
    {
        Assert.Equal(["Fork", "Remove"], Texts(LinkStatusEnum.Subscribed, PublicationRoleEnum.Subscriber, false));
        Assert.Equal(["Show update", "Fork", "Remove"], Texts(LinkStatusEnum.UpdateAvailable, PublicationRoleEnum.Subscriber, true));
        Assert.Equal(["Fork", "Remove"], Texts(LinkStatusEnum.UpdateAvailable, PublicationRoleEnum.Subscriber, false));
    }

    [Fact]
    public async Task Unpublish_AsksForASecondPress_AndRunsItsCommand()
    {
        List<PublicationCommandEnum> ran = [];
        ContextMenuItem item = Assert.Single(PublicationMenu.ItemList(new(LinkStatusEnum.Published, new() { Role = PublicationRoleEnum.Owner }), true, x =>
        {
            ran.Add(x);
            return Task.CompletedTask;
        }));

        await item.Run!();

        Assert.Equal("People who subscribed keep their copy and get no more updates.", item.ConfirmText);
        Assert.Equal([PublicationCommandEnum.Unpublish], ran);
    }
}
