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
        Filter filter = new() { Name = "F", GroupList = [FilterGroup.Default with { BlockList = [block] }] };

        Filter renamed = filter with { Name = "x" };

        Assert.Same(filter.GroupList, renamed.GroupList);
        Assert.Same(filter.CustomColorCollection, renamed.CustomColorCollection);
        Assert.Same(block.RuleList, (block with { Name = "x" }).RuleList);
        Assert.Same(block.BaseTypeList, (block with { BaseTypeList = block.BaseTypeList }).BaseTypeList);
        Assert.Same(filter.GroupList[0].BlockList, (filter.GroupList[0] with { Name = "x" }).BlockList);
    }

    [Fact]
    public void WhatWasPassedIn_CanChange_WithoutTheModelChanging()
    {
        List<FilterRule> source = [FilterRule.Default];
        Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>> colorSource = new() { [FilterColorTypeEnum.Text] = [FilterColor.DefaultText] };
        FilterBlock block = new() { RuleList = source };
        Filter filter = new() { CustomColorCollection = colorSource };

        source.Clear();
        colorSource.Clear();

        Assert.Single(block.RuleList);
        Assert.Single(filter.GetColorList(FilterColorTypeEnum.Text));
    }

    [Fact]
    public void TheCollections_CannotBeWrittenTo()
    {
        FilterBlock block = new() { RuleList = [FilterRule.Default] };
        Filter filter = new();

        Assert.Throws<NotSupportedException>(() => ((IList<FilterRule>)block.RuleList).Clear());
        Assert.Throws<NotSupportedException>(() => ((IDictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>)filter.CustomColorCollection).Clear());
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
        Filter filter = new()
        {
            CustomColorCollection = new Dictionary<FilterColorTypeEnum, IReadOnlyList<FilterColor>>
            {
                [FilterColorTypeEnum.Border] = [FilterColor.DefaultBorder],
                [FilterColorTypeEnum.Text] = [FilterColor.DefaultText]
            }
        };

        Filter result = filter.WithColorList(FilterColorTypeEnum.Border, []);

        Assert.Equal([FilterColorTypeEnum.Border, FilterColorTypeEnum.Text], result.CustomColorCollection.Keys);
        Assert.Empty(result.GetColorList(FilterColorTypeEnum.Border));
        Assert.Same(filter.GetColorList(FilterColorTypeEnum.Text), result.GetColorList(FilterColorTypeEnum.Text));
        Assert.Single(filter.GetColorList(FilterColorTypeEnum.Border));
    }

    [Fact]
    public void Classes_AreReadBack()
    {
        string json = _store.SerializeBlock(new(new() { ClassList = ["Bows"] }, []));

        Assert.Equal(["Bows"], _store.DeserializeBlock(json)!.Block!.ClassList);
    }

    // A hand-edited file may hold null where a list belongs.
    [Fact]
    public void ANullList_InAFile_LoadsAsAnEmptyOne()
    {
        Assert.Empty(_store.DeserializeFilter("""{"Name":"x","GroupList":null}""")!.GroupList);
        Assert.Empty(_store.DeserializeFilter("""{"Name":"x","GroupList":[{"Name":"g","BlockList":null}]}""")!.GroupList[0].BlockList);

        FilterBlock block = _store.DeserializeBlock("""{"Block":{"Name":"b","ClassList":null,"BaseTypeList":null,"RuleList":null}}""")!.Block!;
        Assert.Empty(block.ClassList);
        Assert.Empty(block.BaseTypeList);
        Assert.Empty(block.RuleList);
    }

    // Copies share their lists, which are then written once and referred to.
    [Fact]
    public void SharedLists_AreReadBackAsTheyWere()
    {
        FilterGroup group = FilterGroup.Default with { BlockList = [FilterBlock.Default with { BaseTypeList = [Warden], RuleList = [FilterRule.Default] }] };
        Filter twice = new() { Name = "x", GroupList = [group, group with { ID = Guid.NewGuid() }] };
        FilterCompilerService compiler = new();

        string json = _store.SerializeFilter(twice);

        Assert.Contains("$ref", json);
        Assert.Equal(compiler.Compile(twice).Text, compiler.Compile(_store.DeserializeFilter(json)!).Text);
    }
}
