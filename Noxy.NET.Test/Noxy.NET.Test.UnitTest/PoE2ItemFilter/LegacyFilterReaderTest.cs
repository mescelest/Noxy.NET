using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.PoE2ItemFilter.Storage.Legacy;
using Noxy.NET.Test.MediaPlayer.Fixtures;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;
using static Noxy.NET.Test.PoE2ItemFilter.Fakes.SampleGameData;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Files from before the library keep loading: they become library items under the IDs they had.
public class LegacyFilterReaderTest
{
    private readonly FilterStore _store = new(Path.GetTempPath(), new FakeBaseTypeCatalog(Seed));

    private static string Resource(string name) => File.ReadAllText(Path.Combine(StyleFileFixture.RepositoryRoot(), "Noxy.NET.Test", "Noxy.NET.Test.UnitTest", "PoE2ItemFilter", "Resources", $"{name}.json"));

    private FilterColor ColorOfRule(LibraryExport export, FilterBlock block, FilterKeywordEnum keyword)
    {
        Guid id = block.ColorIDOf(keyword)!.Value;

        return export.ColorList.Single(x => x.Color.ID == id).Color;
    }

    [Fact]
    public void OldFilterFile_BecomesLibraryItems_WithTheSameIDs()
    {
        string json = Resource("FilterEveryRule");
        LegacyFilter old = _store.DeserializeLegacyFilter(json)!;

        LibraryExport export = _store.ReadFilterFile(json)!;

        Assert.Equal(old.ID, export.Filter!.ID);
        Assert.Equal(old.Name, export.Filter.Name);
        Assert.Equal(old.GroupList.Select(x => x.ID), export.Filter.GroupRefList.Select(x => x.GroupID));
        Assert.Equal(old.GroupList.Select(x => x.ID), export.GroupList.Select(x => x.ID));
        Assert.Equal(old.GroupList.SelectMany(x => x.BlockList).Select(x => x.ID), export.BlockList.Select(x => x.ID));
        Assert.Equal(old.CustomColorCollection.Values.SelectMany(x => x).Select(x => x.ID), export.ColorList.Select(x => x.Color.ID));
        Assert.Equal(old.CustomColorCollection.Keys, export.ColorList.Select(x => x.Type).Distinct());
    }

    [Fact]
    public void OldGroupFile_ColorList_BecomesLibraryColors()
    {
        string json = Resource("GroupEveryRule");
        LegacyGroupExport old = _store.DeserializeLegacyGroup(json)!;

        LibraryExport export = _store.ReadFilterFile(json)!;

        Assert.Null(export.Filter);
        Assert.Equal(old.Group.ID, Assert.Single(export.GroupList).ID);
        Assert.Equal(old.ColorList.Select(x => (x.Type, x.Color.ID)), export.ColorList.Select(x => (x.Type, x.Color.ID)));
    }

    [Fact]
    public void OldBlockFile_BecomesALibraryBlock()
    {
        string json = Resource("BlockEveryRule");
        LegacyBlockExport old = _store.DeserializeLegacyBlock(json)!;

        LibraryExport export = _store.ReadFilterFile(json)!;

        Assert.Equal(old.Block!.ID, Assert.Single(export.BlockList).ID);
        Assert.Empty(export.GroupList);
        Assert.Equal(old.Block.RuleList.Select(x => x.ID), export.BlockList[0].RuleList.Select(x => x.ID));
    }

    [Fact]
    public void OldFile_RuleColor_BecomesARefToTheLibraryColor()
    {
        string json = Resource("FilterEveryRule");
        LegacyFilter old = _store.DeserializeLegacyFilter(json)!;

        LibraryExport export = _store.ReadFilterFile(json)!;

        FilterBlock block = export.BlockList.First(x => x.RuleOf(FilterKeywordEnum.SetTextColor) is not null);
        FilterRule<FilterColor?> oldRule = (FilterRule<FilterColor?>)old.GroupList.SelectMany(g => g.BlockList).First(x => x.ID == block.ID).RuleOf(FilterKeywordEnum.SetTextColor)!;

        Assert.Equal(oldRule.Value!.ID, block.ColorIDOf(FilterKeywordEnum.SetTextColor));
        Assert.True(oldRule.Value.ValueEquals(ColorOfRule(export, block, FilterKeywordEnum.SetTextColor)));
    }

    [Fact]
    public void OldFile_RuleColor_NotInTheColorLists_IsAddedAsALibraryColor()
    {
        Guid id = Guid.NewGuid();
        string json = $$$"""{"Block":{"Name":"b","RuleList":[{"$type":"FilterColor","Keyword":"SetBorderColor","Value":{"ID":"{{{id}}}","Name":"Loose","Red":9,"Green":9,"Blue":9,"Alpha":255}}]},"ColorList":[]}""";

        LibraryExport export = _store.ReadFilterFile(json)!;

        FilterColorExport added = Assert.Single(export.ColorList);
        Assert.Equal(id, added.Color.ID);
        Assert.Equal(FilterColorTypeEnum.Border, added.Type);
        Assert.Equal(id, export.BlockList[0].ColorIDOf(FilterKeywordEnum.SetBorderColor));
    }

    [Fact]
    public void SameColorValue_DifferentIDs_StaysTwoColors()
    {
        string json = $$$"""{"Name":"Twins","GroupList":[],"CustomColorCollection":{"Text":[{"ID":"{{{Guid.NewGuid()}}}","Name":"One","Red":1,"Green":2,"Blue":3},{"ID":"{{{Guid.NewGuid()}}}","Name":"Two","Red":1,"Green":2,"Blue":3}]}}""";

        Library library = new Library().Merge(_store.ReadFilterFile(json)!);

        Assert.Equal(2, library.GetColorList(FilterColorTypeEnum.Text).Count);
    }

    [Fact]
    public void NewExport_RoundTrips()
    {
        LibraryExport export = _store.ReadFilterFile(Resource("FilterEveryRule"))!;

        LibraryExport? read = _store.ReadFilterFile(_store.SerializeExport(export));

        Assert.NotNull(read);
        Assert.Equal(export.Filter!.ID, read.Filter!.ID);
        Assert.Equal(export.BlockList.Select(x => x.ID), read.BlockList.Select(x => x.ID));
        Assert.Equal(export.ColorList.Select(x => x.Color.ID), read.ColorList.Select(x => x.Color.ID));
        Assert.Equal(export.BlockList.SelectMany(x => x.RuleList).Select(x => x.ID), read.BlockList.SelectMany(x => x.RuleList).Select(x => x.ID));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{\"Name\":\"x\"}")]
    [InlineData("{\"BlockList\":[]}")]
    public void NotAFile_IsNull(string json)
    {
        Assert.Null(_store.ReadFilterFile(json));
    }
}
