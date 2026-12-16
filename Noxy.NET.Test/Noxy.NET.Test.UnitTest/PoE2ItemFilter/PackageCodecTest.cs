using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class PackageCodecTest
{
    private readonly PackageCodec _codec = new(new FakeBaseTypeCatalog(SampleGameData.Seed));

    private static readonly FilterColor Red = new() { Name = "Red" };
    private static readonly FilterBlock Block = new FilterBlock { Name = "B" }.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID);
    private static readonly LibraryGroup Group = new() { Name = "G", BlockIDList = [Block.ID] };

    private static LibraryExport Export() => new Library().WithColor(FilterColorTypeEnum.Text, Red).WithBlock(Block).WithGroup(Group).ClosureOf(LibraryItemKindEnum.Group, Group.ID).Export;

    [Fact]
    public void WriteThenRead_RoundTrips()
    {
        LibraryExport read = _codec.Read(_codec.Write(Export()))!;

        Assert.Equal(_codec.Write(Export()), _codec.Write(read));
        Assert.Equal([Block.ID], read.GroupList.Single().BlockIDList);
    }

    [Fact]
    public void Hash_IsTheSameForTheSameContent_AndDiffersAfterARename()
    {
        LibraryExport renamed = Export() with { GroupList = [Group with { Name = "Other" }] };

        Assert.Equal(_codec.HashOf(Export()), _codec.HashOf(_codec.Read(_codec.Write(Export()))!));
        Assert.NotEqual(_codec.HashOf(Export()), _codec.HashOf(renamed));
    }

    [Fact]
    public void IsValid_TheClosureOfItsRoot()
    {
        Assert.True(_codec.IsValid(_codec.Write(Export()), LibraryItemKindEnum.Group, Group.ID));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"BlockList":null}""")]
    [InlineData("""{"BlockList":[null]}""")]
    public void IsValid_False_ForNonsense(string json)
    {
        Assert.False(_codec.IsValid(json, LibraryItemKindEnum.Group, Group.ID));
    }

    [Fact]
    public void IsValid_False_ForAMissingBlock_AWrongRoot_AnUnrelatedItem_AndARepeatedID()
    {
        LibraryExport export = Export();

        Assert.False(_codec.IsValid(_codec.Write(export with { BlockList = [] }), LibraryItemKindEnum.Group, Group.ID));
        Assert.False(_codec.IsValid(_codec.Write(export), LibraryItemKindEnum.Group, Block.ID));
        Assert.False(_codec.IsValid(_codec.Write(export), LibraryItemKindEnum.Link, Group.ID));
        Assert.False(_codec.IsValid(_codec.Write(export with { BlockList = [.. export.BlockList, new() { Name = "Extra" }] }), LibraryItemKindEnum.Group, Group.ID));
        Assert.False(_codec.IsValid(_codec.Write(export with { BlockList = [.. export.BlockList, Block] }), LibraryItemKindEnum.Group, Group.ID));
    }
}
