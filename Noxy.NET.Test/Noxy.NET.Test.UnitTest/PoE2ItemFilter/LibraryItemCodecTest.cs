using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class LibraryItemCodecTest
{
    private readonly LibraryItemCodec _codec = new(new FakeBaseTypeCatalog(SampleGameData.Seed));

    private static Library Sample()
    {
        FilterColor red = new() { Name = "Red", Red = 255, Green = 0, Blue = 0 };
        FilterBlock block = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, red.ID);
        LibraryGroup group = new() { Name = "G", BlockIDList = [block.ID] };

        return new Library().WithColor(FilterColorTypeEnum.Text, red).WithBlock(block).WithGroup(group).WithFilter(new() { Name = "F", GroupRefList = [new() { GroupID = group.ID }] });
    }

    [Fact]
    public void ToItems_Then_FromItems_GivesTheSameLibrary()
    {
        Library library = Sample();

        Library read = _codec.FromItems(_codec.ToItems(library));

        Assert.Equal(_codec.ToItems(library), _codec.ToItems(read));
        Assert.Equal(["Red"], read.GetColorList(FilterColorTypeEnum.Text).Select(x => x.Name));
        Assert.Equal(4, _codec.ToItems(read).Count);
    }

    [Fact]
    public void FromItems_LeavesOutDeletedItems()
    {
        Library read = _codec.FromItems([new(LibraryItemKindEnum.Block, Guid.CreateVersion7(), null, true)]);

        Assert.Empty(read.BlockList);
    }

    [Fact]
    public void ChangesBetween_GivesOnlyWhatDiffers_AndMarksWhatIsGone()
    {
        Library before = Sample();
        Guid filterID = before.FilterList[0].ID;
        Guid blockID = before.BlockList[0].ID;
        Library after = before.WithFilter(filterID, x => x with { Name = "Renamed" }).WithoutBlock(blockID);

        IReadOnlyList<LibraryItem> changeList = _codec.ChangesBetween(_codec.ToItems(before), _codec.ToItems(after));

        Assert.Equal([LibraryItemKindEnum.Block, LibraryItemKindEnum.Group, LibraryItemKindEnum.Filter], changeList.Select(x => x.Kind).Order());
        Assert.True(changeList.Single(x => x.Kind == LibraryItemKindEnum.Block).IsDeleted);
    }

    [Fact]
    public void ChangesBetween_AnItemAlreadyDeleted_IsNoChange()
    {
        LibraryItem deleted = new(LibraryItemKindEnum.Block, Guid.CreateVersion7(), null, true);

        Assert.Empty(_codec.ChangesBetween([deleted], []));
    }

    [Fact]
    public void IsValid_TheItemsOfALibrary_AndADeletedItem()
    {
        Assert.All(_codec.ToItems(Sample()), x => Assert.True(_codec.IsValid(x)));
        Assert.True(_codec.IsValid(new(LibraryItemKindEnum.Group, Guid.CreateVersion7(), null, true)));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"$type":"Nonsense"}""")]
    public void IsValid_False_ForWhatIsNotTheItem(string json)
    {
        Assert.False(_codec.IsValid(new(LibraryItemKindEnum.Block, Guid.CreateVersion7(), json, false)));
    }

    [Fact]
    public void IsValid_False_ForAnotherItemsJson_AContradiction_OrAnUnknownKind()
    {
        LibraryItem block = _codec.ToItems(Sample()).Single(x => x.Kind == LibraryItemKindEnum.Block);

        Assert.False(_codec.IsValid(block with { ItemID = Guid.CreateVersion7() }));
        Assert.False(_codec.IsValid(block with { IsDeleted = true }));
        Assert.False(_codec.IsValid(block with { Json = null }));
        Assert.False(_codec.IsValid(block with { Kind = (LibraryItemKindEnum)99 }));
    }

    [Fact]
    public void Links_RoundTripAsItems()
    {
        LibraryLink link = new()
        {
            PublicationID = Guid.NewGuid(),
            Role = PublicationRoleEnum.Subscriber,
            Version = 3,
            VersionTime = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero),
            RootKind = LibraryItemKindEnum.Color,
            RootID = Guid.CreateVersion7(),
            ItemList = [new(LibraryItemKindEnum.Color, Guid.CreateVersion7())],
            Hash = "AB"
        };

        LibraryItem item = Assert.Single(_codec.ToItems(new Library().WithLink(link)));
        LibraryLink read = Assert.Single(_codec.FromItems([item]).LinkList);

        Assert.Equal(LibraryItemKindEnum.Link, item.Kind);
        Assert.Equal(link with { ItemList = read.ItemList }, read);
        Assert.Equal(link.ItemList, read.ItemList);
        Assert.True(_codec.IsValid(item));
        Assert.False(_codec.IsValid(item with { ItemID = Guid.CreateVersion7() }));
    }
}
