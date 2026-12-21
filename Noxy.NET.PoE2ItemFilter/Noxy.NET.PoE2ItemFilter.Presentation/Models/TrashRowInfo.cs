using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Resources;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What a row of the trash shows of an entry: its name, what a restore brings back with it, and what else comes with it. Equal when nothing a row shows changed, so a row redraws only then.
public sealed record TrashRowInfo(Guid EntryID, LibraryItemKindEnum Kind, string Name, string Effect, string? Also, int AlsoCount)
{
    public static TrashRowInfo Of(Library library, TrashEntry entry)
    {
        List<TrashEntry> alsoList = [.. library.RestoreSetOf(entry.ID).Where(x => x.ID != entry.ID)];
        int placeCount = entry.LinkList.Count(x => OwnerExists(library, entry.Kind, x.OwnerID));
        string noun = TrashText.NounOf(entry.Kind);

        return new TrashRowInfo(entry.ID, entry.Kind, string.IsNullOrWhiteSpace(entry.Name) ? string.Format(PresentationTexts.Unnamed, noun) : entry.Name, TrashText.EffectOf(entry.Kind, placeCount), TrashText.AlsoOf(alsoList), alsoList.Count);
    }

    // Where a restored item goes back to: a color into the rules of a block, a block into a group, a group into a filter.
    private static bool OwnerExists(Library library, LibraryItemKindEnum kind, Guid ownerID)
    {
        return kind switch
        {
            LibraryItemKindEnum.Color => library.TryGetBlock(ownerID, out _),
            LibraryItemKindEnum.Block => library.TryGetGroup(ownerID, out _),
            LibraryItemKindEnum.Group => library.TryGetFilter(ownerID, out _),
            LibraryItemKindEnum.Filter => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.AFilterWasUsedByNothingItHasNoPlaceToGoBackTo),
            LibraryItemKindEnum.Link => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem)
        };
    }
}
