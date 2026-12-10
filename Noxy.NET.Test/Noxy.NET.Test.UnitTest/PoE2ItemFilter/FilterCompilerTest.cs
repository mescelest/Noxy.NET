using System.ComponentModel;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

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
        FilterGroupExport package = new FilterStore(Path.GetTempPath(), new FakeBaseTypeCatalog(Seed)).DeserializeGroup(File.ReadAllText(ResourcePath($"{name}.json")))!;
        Filter filter = new() { Name = name, GroupList = [package.Group] };
        foreach (FilterColorExport colorExport in package.ColorList)
        {
            filter.CustomColorCollection[colorExport.Type] = [.. filter.CustomColorCollection[colorExport.Type], colorExport.Color];
        }

        AssertGolden($"Group{name}", new FilterCompilerService().Compile(filter).Text);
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
        shown.BaseTypeList.Add(SeedBaseType("Divine Orb"));
        shown.BaseTypeList.Add(SeedBaseType("Hinekora's Lock"));
        FilterBlock hidden = FilterBlock.Default with { Name = "Hidden", IsShow = false };

        Filter filter = new() { Name = "EveryRuleKind", GroupList = [FilterGroup.Default with { Name = "Everything", BlockList = [shown, hidden] }, FilterGroup.Default with { Name = string.Empty }] };

        AssertGolden("EveryRuleKind", new FilterCompilerService().Compile(filter).Text);
    }

    private static FilterBlock BlockWith(params BaseType[] baseTypeList) => FilterBlock.Default with { BaseTypeList = [.. baseTypeList] };

    private static FilterCompileResult CompileBlocks(params FilterBlock[] blockList)
    {
        Filter filter = new() { Name = "Test", GroupList = [FilterGroup.Default with { Name = "Group", BlockList = blockList }] };

        return new FilterCompilerService().Compile(filter);
    }

    [Fact]
    public void Compile_LeavesOutRemovedItems()
    {
        FilterCompileResult result = CompileBlocks(BlockWith(Warden, Old));

        Assert.Contains("BaseType == \"Warden Bow\"", result.Text);
        Assert.DoesNotContain("Old Bow", result.Text);
        Assert.Equal(1, result.ItemsLeftOut);
        Assert.Equal(0, result.BlocksSkipped);
    }

    // Without its BaseType line the block would match every item in the game.
    [Fact]
    public void Compile_BlockWithOnlyRemovedItems_IsSkipped()
    {
        FilterCompileResult result = CompileBlocks(BlockWith(Old, Relic));

        Assert.DoesNotContain("Show", result.Text);
        Assert.Equal(2, result.ItemsLeftOut);
        Assert.Equal(1, result.BlocksSkipped);
    }

    [Fact]
    public void Compile_SkipsItEvenWithClasses()
    {
        FilterBlock block = BlockWith(Data.Get(Guid.NewGuid()));
        block.ClassList.Add("Bows");

        FilterCompileResult result = CompileBlocks(block);

        Assert.DoesNotContain("Class", result.Text);
        Assert.Equal(1, result.BlocksSkipped);
    }

    [Fact]
    public void Compile_BlockWithoutBaseTypes_IsKept()
    {
        FilterCompileResult result = CompileBlocks(BlockWith());

        Assert.Contains("Show", result.Text);
        Assert.Equal(0, result.BlocksSkipped);
    }

    [Fact]
    public void Compile_TheSameRemovedItemInTwoBlocks_CountsOnce()
    {
        Assert.Equal(1, CompileBlocks(BlockWith(Old, Warden), BlockWith(Old, Short)).ItemsLeftOut);
    }

    [Fact]
    public void Compile_RenamedItem_UsesTheNewName()
    {
        BaseType renamed = new GameData([WardenTerm with { Name = "Warden Longbow" }], []).Get(WardenTerm.ID);
        Filter filter = new() { Name = "Test", GroupList = [FilterGroup.Default with { BlockList = [BlockWith(renamed)] }] };

        Assert.Contains("BaseType == \"Warden Longbow\"", new FilterCompilerService().Compile(filter).Text);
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
