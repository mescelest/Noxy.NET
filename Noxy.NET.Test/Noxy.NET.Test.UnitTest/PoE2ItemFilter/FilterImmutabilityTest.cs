using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class FilterImmutabilityTest
{
    private readonly FilterStore _store = new(Path.GetTempPath(), new FakeBaseTypeCatalog(Data));

    [Fact]
    public void With_LeavesWhatItDoesNotTouchAsItIs()
    {
        FilterBlock block = FilterBlock.Default with { BaseTypeList = [Warden], RuleList = [FilterRule.Default] };
        LibraryGroup group = new() { Name = "G", BlockIDList = [block.ID] };
        Filter filter = new() { Name = "F", GroupRefList = [new() { GroupID = group.ID }] };
        Library library = new Library().WithBlock(block).WithGroup(group).WithFilter(filter);

        Filter renamed = filter with { Name = "x" };

        Assert.Same(filter.GroupRefList, renamed.GroupRefList);
        Assert.Same(library.ColorCollection, (library with { BlockList = [] }).ColorCollection);
        Assert.Same(block.RuleList, (block with { Name = "x" }).RuleList);
        Assert.Same(block.BaseTypeList, (block with { BaseTypeList = block.BaseTypeList }).BaseTypeList);
        Assert.Same(group.BlockIDList, (group with { Name = "x" }).BlockIDList);
    }

    [Fact]
    public void WhatWasPassedIn_CanChange_WithoutTheModelChanging()
    {
        List<FilterRule> source = [FilterRule.Default];
        Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> colorSource = new() { [FilterColorTypeEnum.Text] = [FilterColor.DefaultText] };
        FilterBlock block = new() { RuleList = source };
        Library library = new() { ColorCollection = colorSource };

        source.Clear();
        colorSource.Clear();

        Assert.Single(block.RuleList);
        Assert.Single(library.GetColorList(FilterColorTypeEnum.Text));
    }

    [Fact]
    public void TheCollections_CannotBeWrittenTo()
    {
        FilterBlock block = new() { RuleList = [FilterRule.Default] };
        Library library = new();

        Assert.Throws<NotSupportedException>(() => ((IList<FilterRule>)block.RuleList).Clear());
        Assert.Throws<NotSupportedException>(() => ((IDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>)library.ColorCollection).Clear());
    }

    [Fact]
    public void BaseTypes_KeepTheOrderGiven_AndEachIsThereOnce()
    {
        FilterBlock block = new() { BaseTypeList = [Warden, Relic, Warden] };

        Assert.Equal([Warden, Relic], block.BaseTypeList);
    }

    [Fact]
    public void WithColorList_ReplacesOneType_AndKeepsTheOrderOfTheTypes()
    {
        Library library = new()
        {
            ColorCollection = new Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>
            {
                [FilterColorTypeEnum.Border] = [FilterColor.DefaultBorder],
                [FilterColorTypeEnum.Text] = [FilterColor.DefaultText]
            }
        };

        Library result = library.WithColorList(FilterColorTypeEnum.Border, []);

        Assert.Equal([FilterColorTypeEnum.Border, FilterColorTypeEnum.Text], result.ColorCollection.Keys);
        Assert.Empty(result.GetColorList(FilterColorTypeEnum.Border));
        Assert.Same(library.GetColorList(FilterColorTypeEnum.Text), result.GetColorList(FilterColorTypeEnum.Text));
        Assert.Single(library.GetColorList(FilterColorTypeEnum.Border));
    }

    [Fact]
    public void Classes_AreReadBack()
    {
        string json = _store.SerializeExport(new() { BlockList = [new() { ClassList = ["Bows"] }] });

        Assert.Equal(["Bows"], _store.ReadFilterFile(json)!.BlockList[0].ClassList);
    }

    // A hand-edited file may hold null where a list belongs.
    [Fact]
    public void ANullList_InAFile_LoadsAsAnEmptyOne()
    {
        Assert.Empty(_store.ReadFilterFile("""{"Filter":{"Name":"x","GroupRefList":null},"BlockList":[]}""")!.Filter!.GroupRefList);
        Assert.Empty(_store.ReadFilterFile("""{"GroupList":[{"Name":"g","BlockIDList":null}],"BlockList":[]}""")!.GroupList[0].BlockIDList);
        Assert.Empty(_store.ReadFilterFile("""{"Name":"x","GroupList":null}""")?.GroupList ?? []);

        FilterBlock block = _store.ReadFilterFile("""{"Block":{"Name":"b","ClassList":null,"BaseTypeList":null,"RuleList":null}}""")!.BlockList[0];
        Assert.Empty(block.ClassList);
        Assert.Empty(block.BaseTypeList);
        Assert.Empty(block.RuleList);
    }

    // Blocks shared by two groups are written once and referred to, and read back as one.
    [Fact]
    public void SharedBlocks_AreReadBackAsTheyWere()
    {
        FilterBlock block = FilterBlock.Default with { BaseTypeList = [Warden], RuleList = [FilterRule.Default] };
        LibraryGroup one = new() { Name = "one", BlockIDList = [block.ID] };
        LibraryGroup two = new() { Name = "two", BlockIDList = [block.ID] };
        Filter filter = new() { Name = "x", GroupRefList = [new() { GroupID = one.ID }, new() { GroupID = two.ID }] };
        Library library = new Library().WithBlock(block).WithGroup(one).WithGroup(two).WithFilter(filter);
        FilterCompilerService compiler = new();

        string json = _store.SerializeExport(library.ClosureOf(LibraryItemKindEnum.Filter, filter.ID).Export);

        Assert.Single(_store.ReadFilterFile(json)!.BlockList);
        Assert.Equal(compiler.Compile(library, filter.ID).Text, compiler.Compile(new Library().Merge(_store.ReadFilterFile(json)!), filter.ID).Text);
    }
}
