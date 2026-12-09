using System.ComponentModel;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The compiler writes the text the game reads: a silent change there is a broken filter in game. These compare its output with files that were written by the code as it was before the restructure.
// To write the files again (a change of the output that is meant), run the tests with the environment variable UPDATE_GOLDEN=1.
public class FilterCompilerTest
{
    private const string UpdateVariable = "UPDATE_GOLDEN";

    [Theory]
    [InlineData("Uniques")]
    [InlineData("Currency")]
    [InlineData("Essences")]
    [InlineData("LiquidEmotions")]
    public void Compile_ExampleGroup_MatchesGolden(string name)
    {
        FilterGroupExport package = new FilterStore(Path.GetTempPath()).DeserializeGroup(File.ReadAllText(ResourcePath($"{name}.json")))!;
        Filter filter = new() { Name = name, GroupList = [package.Group] };
        foreach (FilterColorExport colorExport in package.ColorList)
        {
            filter.CustomColorCollection[colorExport.Type] = [.. filter.CustomColorCollection[colorExport.Type], colorExport.Color];
        }

        AssertGolden($"Group{name}", new FilterCompilerService().Compile(filter));
    }

    [Fact]
    public void Compile_EveryRuleKind_MatchesGolden()
    {
        List<FilterRule> ruleList = [];
        foreach (FilterKeywordEnum keyword in Enum.GetValues<FilterKeywordEnum>())
        {
            try
            {
                ruleList.Add(FilterRule.FromKeyword(keyword));
            }
            catch (InvalidEnumArgumentException)
            {
                // A keyword that has no default rule is not part of the file.
            }
        }

        FilterBlock shown = FilterBlock.Default with { Name = "Shown", IsShow = true, RuleList = ruleList };
        shown.ClassList.Add("Currency");
        shown.ClassList.Add("Gems");
        shown.BaseTypeList.Add("Divine Orb");
        shown.BaseTypeList.Add("Hinekora's Lock");
        FilterBlock hidden = FilterBlock.Default with { Name = "Hidden", IsShow = false };

        Filter filter = new() { Name = "EveryRuleKind", GroupList = [FilterGroup.Default with { Name = "Everything", BlockList = [shown, hidden] }, FilterGroup.Default with { Name = string.Empty }] };

        AssertGolden("EveryRuleKind", new FilterCompilerService().Compile(filter));
    }

    private static string ResourcePath(string fileName) => Path.Combine(TestFolder(), "Resources", fileName);

    private static string TestFolder() => Path.Combine(StyleFileFixture.RepositoryRoot(), "Noxy.NET.Test", "Noxy.NET.Test.UnitTest", "PoE2ItemFilter");

    private static void AssertGolden(string name, string actual)
    {
        string path = Path.Combine(TestFolder(), "Golden", $"{name}.filter");
        string text = actual.Replace("\r\n", "\n");

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(path, text);
            return;
        }

        Assert.True(File.Exists(path), $"The golden file {path} is missing: run the tests once with {UpdateVariable}=1 on code whose output is right.");
        Assert.Equal(File.ReadAllText(path).Replace("\r\n", "\n"), text);
    }
}
