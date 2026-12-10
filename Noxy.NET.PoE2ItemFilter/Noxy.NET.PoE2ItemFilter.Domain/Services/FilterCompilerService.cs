using System.Text;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

public class FilterCompilerService
{
    private static string Indent(int level) => new(' ', level * 4);

    // Base types the game no longer has are left out, because it may refuse a filter that names one.
    public FilterCompileResult Compile(Filter filter)
    {
        StringBuilder sb = new();
        HashSet<BaseType> leftOutSet = [];
        int blocksSkipped = 0;

        sb.AppendLine($"# {filter.Name}");
        sb.AppendLine();
        WriteCustomColors(filter, sb);

        foreach (FilterGroup group in filter.GroupList)
        {
            if (!string.IsNullOrWhiteSpace(group.Name))
            {
                sb.AppendLine($"## {group.Name}");
                sb.AppendLine();
            }

            foreach (FilterBlock block in group.BlockList)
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
                    string ruleLine = rule.ToFilterLine();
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

    private static void WriteCustomColors(Filter filter, StringBuilder sb)
    {
        bool hasColors = filter.CustomColorCollection.Any(kvp => kvp.Value.Count > 0);

        if (!hasColors)
            return;

        sb.AppendLine("## Custom Colors");

        foreach ((FilterColorTypeEnum type, IReadOnlyList<FilterColor> list) in filter.CustomColorCollection)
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
