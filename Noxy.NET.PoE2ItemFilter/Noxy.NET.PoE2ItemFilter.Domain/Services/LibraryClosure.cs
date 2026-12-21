using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

// What an item needs: a filter its groups, a group its blocks, a block its colors. One routine for what export, publish and subscribe all need.
public static class LibraryClosure
{
    // The item and everything below it, each once, in dependency order (colors, then blocks, then groups, then the filter). What the library does not have is in MissingList, and the rest is still returned.
    public static LibraryClosureResult Of(Library library, LibraryItemKindEnum kind, Guid id)
    {
        List<FilterColorExport> colorList = [];
        List<FilterBlock> blockList = [];
        List<LibraryGroup> groupList = [];
        List<LibraryClosureMissing> missingList = [];
        Filter? filter = null;

        switch (kind)
        {
            case LibraryItemKindEnum.Color:
                AddColor(id, id);
                break;
            case LibraryItemKindEnum.Block:
                AddBlock(id, id);
                break;
            case LibraryItemKindEnum.Group:
                AddGroup(id, id);
                break;
            case LibraryItemKindEnum.Filter:
                if (library.TryGetFilter(id, out filter))
                {
                    foreach (FilterGroupRef groupRef in filter.GroupRefList) AddGroup(groupRef.GroupID, id);
                }
                else
                {
                    missingList.Add(new(LibraryItemKindEnum.Filter, id, id));
                }

                break;
            case LibraryItemKindEnum.Link:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.ALinkIsNotAnItemTheUserWorksWith);
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, DomainTexts.NotAKindOfLibraryItem);
        }

        return new(new LibraryExport { ColorList = colorList, BlockList = blockList, GroupList = groupList, Filter = filter }, missingList);

        void AddColor(Guid colorID, Guid neededBy)
        {
            if (colorList.Any(x => x.Color.ID == colorID)) return;

            foreach ((FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) in library.ColorCollection)
            {
                if (list.FirstOrDefault(x => x.ID == colorID) is not { } color) continue;

                colorList.Add(new(type, color));
                return;
            }

            missingList.Add(new(LibraryItemKindEnum.Color, colorID, neededBy));
        }

        void AddBlock(Guid blockID, Guid neededBy)
        {
            if (blockList.Any(x => x.ID == blockID)) return;

            if (!library.TryGetBlock(blockID, out FilterBlock? block))
            {
                missingList.Add(new(LibraryItemKindEnum.Block, blockID, neededBy));
                return;
            }

            foreach (FilterRule<FilterColorRef?> rule in block.RuleList.OfType<FilterRule<FilterColorRef?>>())
            {
                if (rule.Value is not null) AddColor(rule.Value.ColorID, blockID);
            }

            blockList.Add(block);
        }

        void AddGroup(Guid groupID, Guid neededBy)
        {
            if (groupList.Any(x => x.ID == groupID)) return;

            if (!library.TryGetGroup(groupID, out LibraryGroup? group))
            {
                missingList.Add(new(LibraryItemKindEnum.Group, groupID, neededBy));
                return;
            }

            foreach (Guid blockID in group.BlockIDList) AddBlock(blockID, groupID);

            groupList.Add(group);
        }
    }
}

// The export of an item, and what it needs that the library does not have.
public sealed record LibraryClosureResult(LibraryExport Export, IReadOnlyList<LibraryClosureMissing> MissingList);

// An item of the library that is gone, and the one that needs it.
public sealed record LibraryClosureMissing(LibraryItemKindEnum Kind, Guid ID, Guid NeededByID);
