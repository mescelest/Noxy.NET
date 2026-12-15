using System.Text;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

public class FilterCompilerService
{
    private static string Indent(int level) => new(' ', level * 4);

    // Base types the game no longer has are left out, because it may refuse a filter that names one.
    // A group, block or color that it names and the library does not have is an error in the result, and the rest is still written.
    public FilterCompileResult Compile(Library library, Guid filterID)
    {
        if (!library.TryGetFilter(filterID, out Filter? filter)) return new FilterCompileResult(string.Empty, 0, 0) { ErrorList = [$"Filter {filterID} is not in the library."] };

        List<string> errorList = [];
        List<(string Name, IEnumerable<FilterBlock> BlockList)> groupList = [];

        foreach (FilterGroupRef groupRef in filter.GroupRefList.Where(x => x.IsEnabled))
        {
            if (!library.TryGetGroup(groupRef.GroupID, out LibraryGroup? group))
            {
                errorList.Add($"Group {groupRef.GroupID} of filter \"{filter.Name}\" is not in the library.");
                continue;
            }

            List<FilterBlock> blockList = [];
            foreach (Guid blockID in group.BlockIDList)
            {
                if (library.TryGetBlock(blockID, out FilterBlock? block)) blockList.Add(block);
                else errorList.Add($"Block {blockID} of group \"{group.Name}\" is not in the library.");
            }

            groupList.Add((group.Name, blockList));
        }

        string? LineOf(FilterBlock block, FilterRule rule)
        {
            if (rule is not FilterRule<FilterColorRef?> colorRule) return rule.ToFilterLine();
            if (colorRule.Value is null) return null;
            if (library.TryGetColor(colorRule.Value.ColorID, out FilterColor? color)) return $"{rule.Keyword} {color}";

            errorList.Add($"Color {colorRule.Value.ColorID} of block \"{block.Name}\" is not in the library.");
            return null;
        }

        FilterCompileResult result = Write(filter.Name, library.ColorCollection, groupList, LineOf);

        return result with { ErrorList = errorList };
    }

    private static FilterCompileResult Write(string name, IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> colorCollection, IReadOnlyList<(string Name, IEnumerable<FilterBlock> BlockList)> groupList,
        Func<FilterBlock, FilterRule, string?> lineOf)
    {
        StringBuilder sb = new();
        HashSet<BaseType> leftOutSet = [];
        int blocksSkipped = 0;

        sb.AppendLine($"# {name}");
        sb.AppendLine();
        WriteCustomColors(colorCollection, sb);

        foreach ((string groupName, IEnumerable<FilterBlock> blockList) in groupList)
        {
            if (!string.IsNullOrWhiteSpace(groupName))
            {
                sb.AppendLine($"## {groupName}");
                sb.AppendLine();
            }

            foreach (FilterBlock block in blockList)
            {
                leftOutSet.UnionWith(block.BaseTypeList.Where(x => x.IsOutdated));
                List<string> baseTypeNameList = [.. block.BaseTypeList.Where(x => !x.IsOutdated).Select(x => x.Name)];

                // A block that asked for certain base types and has none left would match far more without the line, so it is not written at all.
                if (block.BaseTypeList.Count > 0 && baseTypeNameList.Count == 0)
                {
                    blocksSkipped++;
                    continue;
                }

                sb.AppendLine(block.IsShow ? "Show" : "Hide");

                if (block.ClassList.Count > 0)
                {
                    string classes = string.Join(" ", block.ClassList.Select(c => $"\"{c}\""));
                    sb.AppendLine($"{Indent(1)}Class == {classes}");
                }

                if (baseTypeNameList.Count > 0)
                {
                    string bases = string.Join(" ", baseTypeNameList.Select(b => $"\"{b}\""));
                    sb.AppendLine($"{Indent(1)}BaseType == {bases}");
                }

                foreach (FilterRule rule in block.RuleList)
                {
                    string? ruleLine = lineOf(block, rule);
                    if (!string.IsNullOrWhiteSpace(ruleLine))
                    {
                        sb.AppendLine($"{Indent(1)}{ruleLine}");
                    }
                }

                sb.AppendLine();
            }
        }

        return new(sb.ToString(), leftOutSet.Count, blocksSkipped);
    }

    private static void WriteCustomColors(IReadOnlyDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> colorCollection, StringBuilder sb)
    {
        bool hasColors = colorCollection.Any(kvp => kvp.Value.Count > 0);

        if (!hasColors)
            return;

        sb.AppendLine("## Custom Colors");

        foreach ((FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) in colorCollection)
        {
            if (list.Count == 0) continue;

            sb.AppendLine($"### {type}");
            sb.AppendLine("#");

            foreach (FilterColor color in list)
            {
                sb.AppendLine($"# {color.Name}: {color} ({color.ToHex()})");
            }

            sb.AppendLine("#");
        }
    }
}
