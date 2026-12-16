using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// A group or a block of the library as the picker lists it, when one is added to a filter or a group. What is there already is shown but cannot be chosen again.
public sealed record PickerItem(Guid ID, string Name, string Summary, bool IsSubscribed, bool IsDisabled)
{
    private static string UnnamedGroup => PresentationTexts.UnnamedGroup;
    private static string UnnamedBlock => PresentationTexts.UnnamedBlock;

    public static IReadOnlyList<PickerItem> OfGroups(Library library, IEnumerable<LibraryGroup> groupList, IReadOnlyCollection<Guid> alreadyThere)
    {
        return [.. groupList.Select(x => new PickerItem(x.ID, NameOf(x.Name, UnnamedGroup), CountText.Of(x.BlockIDList.Count, PresentationTexts.NounBlock), library.IsReadOnly(LibraryItemKindEnum.Group, x.ID), alreadyThere.Contains(x.ID)))];
    }

    public static IReadOnlyList<PickerItem> OfBlocks(Library library, IEnumerable<FilterBlock> blockList, IReadOnlyCollection<Guid> alreadyThere)
    {
        return [.. blockList.Select(x => new PickerItem(x.ID, NameOf(x.Name, UnnamedBlock), $"{CountText.Of(x.RuleCount, PresentationTexts.NounRule)} · {CountText.Of(x.BaseTypeCount, PresentationTexts.NounBaseType)}", library.IsReadOnly(LibraryItemKindEnum.Block, x.ID), alreadyThere.Contains(x.ID)))];
    }

    private static string NameOf(string name, string unnamed) => string.IsNullOrWhiteSpace(name) ? unnamed : name;
}
