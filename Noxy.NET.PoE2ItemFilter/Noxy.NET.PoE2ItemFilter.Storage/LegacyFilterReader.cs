using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage.Legacy;

namespace Noxy.NET.PoE2ItemFilter.Storage;

// Files from before the library: a filter, a group and a block each held what they use. They become library items under the IDs they had.
internal static class LegacyFilterReader
{
    public static LibraryExport FromFilter(LegacyFilter filter)
    {
        Builder builder = new();

        foreach ((FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) in filter.CustomColorCollection)
        {
            foreach (FilterColor color in list) builder.AddColor(type, color);
        }

        List<FilterGroupRef> groupRefList = [];
        foreach (LegacyGroup group in filter.GroupList)
        {
            builder.AddGroup(group);
            groupRefList.Add(new() { GroupID = group.ID });
        }

        return builder.ToExport() with { Filter = new Filter { ID = filter.ID, Name = filter.Name, GroupRefList = groupRefList } };
    }

    public static LibraryExport FromGroup(LegacyGroupExport package)
    {
        Builder builder = new();

        foreach (FilterColorExport colorExport in package.ColorList) builder.AddColor(colorExport.Type, colorExport.Color);
        builder.AddGroup(package.Group);

        return builder.ToExport();
    }

    public static LibraryExport FromBlock(LegacyBlockExport package)
    {
        Builder builder = new();

        foreach (FilterColorExport colorExport in package.ColorList) builder.AddColor(colorExport.Type, colorExport.Color);
        if (package.Block is not null) builder.AddBlock(package.Block);

        return builder.ToExport();
    }

    private sealed class Builder
    {
        private readonly List<FilterColorExport> _colorList = [];
        private readonly List<FilterBlock> _blockList = [];
        private readonly List<LibraryGroup> _groupList = [];

        public void AddColor(FilterColorTypeEnum type, FilterColor color)
        {
            if (_colorList.All(x => x.Color.ID != color.ID)) _colorList.Add(new(type, color));
        }

        public void AddGroup(LegacyGroup group)
        {
            foreach (FilterBlock block in group.BlockList) AddBlock(block);

            if (_groupList.All(x => x.ID != group.ID)) _groupList.Add(new() { ID = group.ID, Name = group.Name, BlockIDList = [.. group.BlockList.Select(x => x.ID)] });
        }

        // A rule's color is the color of the library with its ID. One that is not in the file's color lists is added, so nothing is lost.
        public void AddBlock(FilterBlock block)
        {
            if (_blockList.Any(x => x.ID == block.ID)) return;

            List<FilterRule> ruleList = [];
            foreach (FilterRule rule in block.RuleList)
            {
                if (rule is not FilterRule<FilterColor?> colorRule)
                {
                    ruleList.Add(rule);
                    continue;
                }

                if (colorRule.Value is { } color) AddColor(TypeOf(rule.Keyword), color);

                ruleList.Add(new FilterRule<FilterColorRef?> { ID = rule.ID, Keyword = rule.Keyword, Value = colorRule.Value is null ? null : new FilterColorRef(colorRule.Value.ID) });
            }

            _blockList.Add(block with { RuleList = ruleList });
        }

        public LibraryExport ToExport() => new() { ColorList = _colorList, BlockList = _blockList, GroupList = _groupList };

        private static FilterColorTypeEnum TypeOf(FilterKeywordEnum keyword)
        {
            return keyword switch
            {
                FilterKeywordEnum.SetTextColor => FilterColorTypeEnum.Text,
                FilterKeywordEnum.SetBorderColor => FilterColorTypeEnum.Border,
                FilterKeywordEnum.SetBackgroundColor => FilterColorTypeEnum.Background,
                _ => throw new InvalidOperationException($"{keyword} takes no color.")
            };
        }
    }
}
