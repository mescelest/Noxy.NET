using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Publications;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The link of an item and how it stands. From the link alone while the server has not been asked.
public sealed record LinkStatus(LinkStatusEnum Status, LibraryLink? Link)
{
    public static LinkStatus Of(Library library, LibraryItemKindEnum kind, Guid id, PublicationState publications, IPackageCodec codec)
    {
        if (library.LinkOfRoot(kind, id) is not { } link) return new(LinkStatusEnum.None, null);

        PublicationInfo? info = publications.InfoByID.GetValueOrDefault(link.PublicationID);

        return new(link.Role switch
        {
            PublicationRoleEnum.Owner or PublicationRoleEnum.Editor => OwnStatus(library, link, info, codec),
            PublicationRoleEnum.Subscriber => SubscriberStatus(link, info, publications.CheckedIDSet.Contains(link.PublicationID)),
            _ => throw new InvalidOperationException($"{link.Role} is not a role.")
        }, link);
    }

    private static LinkStatusEnum OwnStatus(Library library, LibraryLink link, PublicationInfo? info, IPackageCodec codec)
    {
        if (info?.IsWithdrawn == true) return LinkStatusEnum.Unpublished;

        return codec.HashOf(library.ClosureOf(link.RootKind, link.RootID).Export) == link.Hash ? LinkStatusEnum.Published : LinkStatusEnum.UnpublishedChanges;
    }

    private static LinkStatusEnum SubscriberStatus(LibraryLink link, PublicationInfo? info, bool isChecked)
    {
        if (info is null) return isChecked ? LinkStatusEnum.Unavailable : LinkStatusEnum.Subscribed;
        if (info.IsWithdrawn) return LinkStatusEnum.Unavailable;

        return info.LatestVersion > link.Version ? LinkStatusEnum.UpdateAvailable : LinkStatusEnum.Subscribed;
    }
}
