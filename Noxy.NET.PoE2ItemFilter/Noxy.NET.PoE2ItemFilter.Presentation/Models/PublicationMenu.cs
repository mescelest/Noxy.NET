using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What the menu of an item offers about its publication.
public static class PublicationMenu
{
    public static List<ContextMenuItem> ItemList(LinkStatus status, bool isSignedIn, Func<PublicationCommandEnum, Task> run)
    {
        return status.Link?.Role == PublicationRoleEnum.Subscriber ? Subscriber(status, isSignedIn, run) : Own(status, isSignedIn, run);
    }

    // Fork and Remove only change the library, so they need no server.
    private static List<ContextMenuItem> Subscriber(LinkStatus status, bool isSignedIn, Func<PublicationCommandEnum, Task> run)
    {
        List<ContextMenuItem> list = [];
        if (isSignedIn && status.Status == LinkStatusEnum.UpdateAvailable) list.Add(ContextMenuItem.Item(PresentationTexts.ShowUpdate, () => run(PublicationCommandEnum.ShowUpdate), icon: "difference"));

        list.Add(ContextMenuItem.Item(PresentationTexts.Fork, () => run(PublicationCommandEnum.Fork), icon: "fork_right"));
        list.Add(ContextMenuItem.Item(PresentationTexts.Remove, () => run(PublicationCommandEnum.Remove), isDestructive: true, icon: "remove_circle_outline",
            confirmText: PresentationTexts.ItLeavesYourLibraryYouCan));

        return list;
    }

    private static List<ContextMenuItem> Own(LinkStatus status, bool isSignedIn, Func<PublicationCommandEnum, Task> run)
    {
        List<ContextMenuItem> list = [];
        if (!isSignedIn) return list;

        ContextMenuItem publish = ContextMenuItem.Item(status.Status == LinkStatusEnum.None ? PresentationTexts.Publish : PresentationTexts.PublishChanges, () => run(PublicationCommandEnum.Publish), icon: "publish");
        ContextMenuItem unpublish = ContextMenuItem.Item(PresentationTexts.Unpublish, () => run(PublicationCommandEnum.Unpublish), isDestructive: true, icon: "unpublished",
            confirmText: PresentationTexts.PeopleWhoSubscribedKeepTheirCopy);

        switch (status.Status)
        {
            case LinkStatusEnum.None:
            case LinkStatusEnum.Unpublished:
                list.Add(publish);
                break;
            case LinkStatusEnum.Published:
                list.Add(unpublish);
                break;
            case LinkStatusEnum.UnpublishedChanges:
                list.Add(publish);
                list.Add(unpublish);
                break;
            case LinkStatusEnum.Subscribed:
            case LinkStatusEnum.UpdateAvailable:
            case LinkStatusEnum.Unavailable:
                throw new InvalidOperationException($"{status.Status} is only for a subscriber.");
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status.Status, null);
        }

        return list;
    }
}
