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
        LibraryExport export = new FilterStore(Path.GetTempPath(), new FakeBaseTypeCatalog(Seed)).ReadFilterFile(File.ReadAllText(ResourcePath($"{name}.json")))!;
        Filter filter = new() { Name = name, GroupRefList = [.. export.GroupList.Select(g => new FilterGroupRef { GroupID = g.ID })] };
        Library library = new Library().Merge(export).WithFilter(filter);

        AssertGolden($"Group{name}", new FilterCompilerService().Compile(library, filter.ID).Text);
    }

    [Fact]
    public void Compile_EveryRuleKind_MatchesGolden()
    {
        // The colors a new rule of the keyword had before rules pointed into the library.
        FilterColor text = FilterColor.DefaultText;
        FilterColor border = FilterColor.DefaultBorder;
        FilterColor background = FilterColor.DefaultBackground;

        List<FilterRule> ruleList = [];
        foreach (FilterKeywordEnum keyword in Enum.GetValues<FilterKeywordEnum>())
        {
            try
            {
                FilterRule rule = FilterRule.FromKeyword(keyword);
                Guid? colorID = keyword switch
                {
                    FilterKeywordEnum.SetTextColor => text.ID,
                    FilterKeywordEnum.SetBorderColor => border.ID,
                    FilterKeywordEnum.SetBackgroundColor => background.ID,
                    _ => null
                };

                ruleList.Add(colorID is { } id ? ((FilterRule<FilterColorRef?>)rule) with { Value = new FilterColorRef(id) } : rule);
            }
            catch (InvalidEnumArgumentException)
            {
                // A keyword that has no default rule is not part of the file.
            }
        }

        FilterBlock shown = FilterBlock.Default with { Name = "Shown", IsShow = true, RuleList = ruleList };
        shown = shown with { ClassList = ["Currency", "Gems"], BaseTypeList = [SeedBaseType("Divine Orb"), SeedBaseType("Hinekora's Lock")] };
        FilterBlock hidden = FilterBlock.Default with { Name = "Hidden", IsShow = false };

        LibraryGroup everything = new() { Name = "Everything", BlockIDList = [shown.ID, hidden.ID] };
        FilterBlock plain = FilterBlock.Default;
        LibraryGroup unnamed = new() { Name = string.Empty, BlockIDList = [plain.ID] };
        Filter filter = new() { Name = "EveryRuleKind", GroupRefList = [new() { GroupID = everything.ID }, new() { GroupID = unnamed.ID }] };
        Library library = new Library()
            .WithColor(FilterColorTypeEnum.Text, text).WithColor(FilterColorTypeEnum.Border, border).WithColor(FilterColorTypeEnum.Background, background)
            .WithBlock(shown).WithBlock(hidden).WithBlock(plain).WithGroup(everything).WithGroup(unnamed).WithFilter(filter);

        AssertGolden("EveryRuleKind", new FilterCompilerService().Compile(library, filter.ID).Text);
    }

    private static FilterBlock BlockWith(params BaseType[] baseTypeList) => FilterBlock.Default with { BaseTypeList = [.. baseTypeList] };

    private static FilterCompileResult CompileBlocks(params FilterBlock[] blockList)
    {
        LibraryGroup group = new() { Name = "Group", BlockIDList = [.. blockList.Select(b => b.ID)] };
        Filter filter = new() { Name = "Test", GroupRefList = [new() { GroupID = group.ID }] };
        Library library = new Library().WithGroup(group).WithFilter(filter);
        foreach (FilterBlock block in blockList) library = library.WithBlock(block);

        return new FilterCompilerService().Compile(library, filter.ID);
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
        FilterBlock block = BlockWith(Data.Get(Guid.NewGuid())) with { ClassList = ["Bows"] };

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
        Assert.Contains("BaseType == \"Warden Longbow\"", CompileBlocks(BlockWith(renamed)).Text);
    }

    #region -- Compile through the library --

    private static readonly FilterColor LibraryRed = new() { Name = "Red", Red = 255, Green = 1, Blue = 2 };
    private static readonly FilterBlock LibraryBlock = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, LibraryRed.ID) with { Name = "Loud" };
    private static readonly LibraryGroup LibraryGroupOne = new() { Name = "One", BlockIDList = [LibraryBlock.ID] };
    private static readonly Filter FilterOne = new() { Name = "Mine", GroupRefList = [new() { GroupID = LibraryGroupOne.ID }] };

    private static Library LibraryOf() => new Library().WithColor(FilterColorTypeEnum.Text, LibraryRed).WithBlock(LibraryBlock).WithGroup(LibraryGroupOne).WithFilter(FilterOne);

    [Fact]
    public void Compile_ResolvesGroupsBlocksAndColors()
    {
        FilterCompileResult result = new FilterCompilerService().Compile(LibraryOf(), FilterOne.ID);

        Assert.Empty(result.ErrorList);
        Assert.Contains("## One", result.Text);
        Assert.Contains("    SetTextColor 255 1 2", result.Text);
    }

    [Fact]
    public void Compile_SkipsDisabledGroups()
    {
        Library library = LibraryOf().WithFilter(FilterOne.ID, f => f.WithGroupEnabled(LibraryGroupOne.ID, false));

        Assert.DoesNotContain("## One", new FilterCompilerService().Compile(library, FilterOne.ID).Text);
    }

    [Fact]
    public void Compile_MissingBlock_IsAnErrorThatNamesIt()
    {
        Library library = LibraryOf().WithGroup(LibraryGroupOne with { BlockIDList = [LibraryBlock.ID, Guid.Parse("55555555-5555-5555-5555-555555555555")] });

        FilterCompileResult result = new FilterCompilerService().Compile(library, FilterOne.ID);

        Assert.Contains("55555555-5555-5555-5555-555555555555", Assert.Single(result.ErrorList));
        Assert.Contains("SetTextColor 255 1 2", result.Text);
    }

    [Fact]
    public void Compile_MissingColor_IsAnErrorThatNamesIt()
    {
        Library library = LibraryOf().WithBlock(LibraryBlock.ID, b => b.WithColorRef(FilterKeywordEnum.SetTextColor, Guid.Parse("66666666-6666-6666-6666-666666666666")));

        FilterCompileResult result = new FilterCompilerService().Compile(library, FilterOne.ID);

        Assert.Contains("66666666-6666-6666-6666-666666666666", Assert.Single(result.ErrorList));
        Assert.DoesNotContain("SetTextColor", result.Text);
        Assert.Contains("Show", result.Text);
    }

    [Fact]
    public void Compile_MissingFilter_IsAnErrorThatNamesIt()
    {
        Guid id = Guid.NewGuid();

        FilterCompileResult result = new FilterCompilerService().Compile(LibraryOf(), id);

        Assert.Contains(id.ToString(), Assert.Single(result.ErrorList));
    }

    [Fact]
    public void Compile_TwoFilters_SameGroup_BothSeeTheEdit()
    {
        Filter other = new() { Name = "Other", GroupRefList = [new() { GroupID = LibraryGroupOne.ID }] };
        Library library = LibraryOf().WithFilter(other).WithBlock(LibraryBlock.ID, b => b with { Name = "Edited", IsShow = false });
        FilterCompilerService compiler = new();

        Assert.Contains("Hide", compiler.Compile(library, FilterOne.ID).Text);
        Assert.Contains("Hide", compiler.Compile(library, other.ID).Text);
    }

    #endregion -- Compile through the library --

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
