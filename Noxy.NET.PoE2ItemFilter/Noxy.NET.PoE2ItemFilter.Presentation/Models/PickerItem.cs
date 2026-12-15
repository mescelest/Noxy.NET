using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// A group or a block of the library as the picker lists it, when one is added to a filter or a group. What is there already is shown but cannot be chosen again.
public sealed record PickerItem(Guid ID, string Name, string Summary, bool IsSubscribed, bool IsDisabled)
{
    private const string UnnamedGroup = "Unnamed group";
    private const string UnnamedBlock = "Unnamed block";

    public static IReadOnlyList<PickerItem> OfGroups(IEnumerable<LibraryGroup> groupList, IReadOnlyCollection<Guid> alreadyThere)
    {
        return [.. groupList.Select(x => new PickerItem(x.ID, NameOf(x.Name, UnnamedGroup), CountText.Of(x.BlockIDList.Count, "block"), x.Origin is not null, alreadyThere.Contains(x.ID)))];
    }

    public static IReadOnlyList<PickerItem> OfBlocks(IEnumerable<FilterBlock> blockList, IReadOnlyCollection<Guid> alreadyThere)
    {
        return [.. blockList.Select(x => new PickerItem(x.ID, NameOf(x.Name, UnnamedBlock), $"{CountText.Of(x.RuleCount, "rule")} · {CountText.Of(x.BaseTypeCount, "base type")}", x.Origin is not null, alreadyThere.Contains(x.ID)))];
    }

    private static string NameOf(string name, string unnamed) => string.IsNullOrWhiteSpace(name) ? unnamed : name;
}
