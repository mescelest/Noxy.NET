using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Resources;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// One that uses a library item, as the popover of "Used in N" lists it: a block that sets a color, a group that holds a block, a filter that uses a group.
public sealed record UsageEntry(Guid ID, LibraryItemKindEnum Kind, string Name)
{
    // Where it is edited. A filter has no page of its own: it is opened, and its overview is the page.
    public string? Href
    {
        get
        {
            return Kind switch
            {
                LibraryItemKindEnum.Block => FilterLocation.BlockPath(null, ID, true),
                LibraryItemKindEnum.Group => FilterLocation.GroupPath(ID, true),
                LibraryItemKindEnum.Filter => null,
                LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(Kind), Kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
                LibraryItemKindEnum.Color => throw new ArgumentOutOfRangeException(nameof(Kind), Kind, DomainTexts.NothingIsUsedByAColorAColorIsOnlyEverWhatIsUsed),
                _ => throw new ArgumentOutOfRangeException(nameof(Kind), Kind, DomainTexts.NotAKindOfLibraryItem)
            };
        }
    }

    // The kind of what uses an item of this kind.
    public static LibraryItemKindEnum UserKindOf(LibraryItemKindEnum kind)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => LibraryItemKindEnum.Block,
            LibraryItemKindEnum.Block => LibraryItemKindEnum.Group,
            LibraryItemKindEnum.Group => LibraryItemKindEnum.Filter,
            LibraryItemKindEnum.Filter => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.AFilterIsUsedByNothing),
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem)
        };
    }
}
