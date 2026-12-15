using System.Text.Json;
using System.Text.Json.Serialization;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The library: colors, blocks, groups and filters that belong to the user, and what deleting one of them does to what used it.
public class LibraryTest
{
    private static readonly FilterColor Red = new() { Name = "Red", Red = 255, Green = 0, Blue = 0 };
    private static readonly FilterColor Blue = new() { Name = "Blue", Red = 0, Green = 0, Blue = 255 };

    private static readonly FilterBlock Loud = FilterBlock.Default.WithColorRef(FilterKeywordEnum.SetTextColor, Red.ID) with { Name = "Loud" };
    private static readonly FilterBlock Quiet = FilterBlock.Default with { Name = "Quiet" };

    private static readonly LibraryGroup First = new() { Name = "First", BlockIDList = [Loud.ID, Quiet.ID] };
    private static readonly LibraryGroup Second = new() { Name = "Second", BlockIDList = [Loud.ID] };

    private static readonly Filter Early = new() { Name = "Early", GroupRefList = [new() { GroupID = First.ID }, new() { GroupID = Second.ID, IsEnabled = false }] };
    private static readonly Filter Late = new() { Name = "Late", GroupRefList = [new() { GroupID = First.ID }] };

    private static Library Sample() => new Library()
        .WithColor(FilterColorTypeEnum.Text, Red)
        .WithColor(FilterColorTypeEnum.Text, Blue)
        .WithBlock(Loud).WithBlock(Quiet)
        .WithGroup(First).WithGroup(Second)
        .WithFilter(Early).WithFilter(Late);

    [Fact]
    public void Library_WithBlock_KeepsTheInstanceWhenNothingChanges()
    {
        Library library = Sample();

        Assert.Same(library, library.WithBlock(Loud));
        Assert.Same(library, library.WithBlock(Loud.ID, x => x));
        Assert.Same(library, library.WithColor(FilterColorTypeEnum.Text, Red));
        Assert.Same(library, library.WithGroup(First));
        Assert.Same(library, library.WithFilter(Early));
        Assert.Same(library, library.WithBlock(Guid.NewGuid(), x => x with { Name = "x" }));
    }

    [Fact]
    public void Library_WithBlock_ReplacesTheBlockWithThatID()
    {
        Library library = Sample().WithBlock(Quiet.ID, x => x with { Name = "Renamed" });

        Assert.Equal(2, library.BlockList.Count);
        Assert.Equal("Renamed", library.BlockList.Single(x => x.ID == Quiet.ID).Name);
    }

    [Fact]
    public void Library_WithoutColor_ClearsTheRuleInEveryBlockThatUsedIt()
    {
        Library library = Sample().WithoutColor(Red.ID);

        Assert.False(library.TryGetColor(Red.ID, out _));
        Assert.Null(library.BlockList.Single(x => x.ID == Loud.ID).ColorIDOf(FilterKeywordEnum.SetTextColor));
        Assert.Single(library.TrashList);
    }

    [Fact]
    public void Library_WithoutBlock_RemovesItFromEveryGroup()
    {
        Library library = Sample().WithoutBlock(Loud.ID);

        Assert.DoesNotContain(library.BlockList, x => x.ID == Loud.ID);
        Assert.All(library.GroupList, g => Assert.DoesNotContain(Loud.ID, g.BlockIDList));
        Assert.Equal([Quiet.ID], library.GroupList.Single(x => x.ID == First.ID).BlockIDList);
    }

    [Fact]
    public void Library_WithoutGroup_RemovesItFromEveryFilter()
    {
        Library library = Sample().WithoutGroup(First.ID);

        Assert.DoesNotContain(library.GroupList, x => x.ID == First.ID);
        Assert.All(library.FilterList, f => Assert.False(f.Uses(First.ID)));
        Assert.True(library.FilterList.Single(x => x.ID == Early.ID).Uses(Second.ID));
    }

    [Fact]
    public void Library_Usage_ListsTheDependants()
    {
        Library library = Sample();

        Assert.Equal([Loud.ID], library.UsedBy(LibraryItemKindEnum.Color, Red.ID));
        Assert.Empty(library.UsedBy(LibraryItemKindEnum.Color, Blue.ID));
        Assert.Equal([First.ID, Second.ID], library.UsedBy(LibraryItemKindEnum.Block, Loud.ID));
        Assert.Equal([Early.ID, Late.ID], library.UsedBy(LibraryItemKindEnum.Group, First.ID));
        Assert.Empty(library.UsedBy(LibraryItemKindEnum.Filter, Early.ID));
    }

    [Fact]
    public void Library_TrashedColor_RestoresItsLinks()
    {
        Library library = Sample();
        Library deleted = library.WithoutColor(Red.ID);

        Library restored = deleted.Restore(deleted.TrashList.Single().ID);

        Assert.Empty(restored.TrashList);
        Assert.Equal(Red.ID, restored.BlockList.Single(x => x.ID == Loud.ID).ColorIDOf(FilterKeywordEnum.SetTextColor));
        Assert.Equal(library.GetColorList(FilterColorTypeEnum.Text).Select(x => x.ID), restored.GetColorList(FilterColorTypeEnum.Text).Select(x => x.ID));
    }

    [Fact]
    public void Library_TrashedBlock_RestoresItsPlaceInEveryGroup()
    {
        Library deleted = Sample().WithoutBlock(Loud.ID);

        Library restored = deleted.Restore(deleted.TrashList.Single().ID);

        Assert.Equal([Loud.ID, Quiet.ID], restored.GroupList.Single(x => x.ID == First.ID).BlockIDList);
        Assert.Equal([Loud.ID], restored.GroupList.Single(x => x.ID == Second.ID).BlockIDList);
    }

    [Fact]
    public void Library_TrashedGroup_RestoresItsPlaceAndStateInEveryFilter()
    {
        Library deleted = Sample().WithoutGroup(Second.ID);

        Library restored = deleted.Restore(deleted.TrashList.Single().ID);

        FilterGroupRef groupRef = restored.FilterList.Single(x => x.ID == Early.ID).GroupRefList[1];
        Assert.Equal(Second.ID, groupRef.GroupID);
        Assert.False(groupRef.IsEnabled);
    }

    [Fact]
    public void Library_Restore_IgnoresAPlaceThatIsGone()
    {
        Library deleted = Sample().WithoutBlock(Loud.ID).WithoutGroup(Second.ID);

        Library restored = deleted.Restore(deleted.TrashList.First().ID);

        Assert.True(restored.TryGetBlock(Loud.ID, out _));
        Assert.Equal([Loud.ID, Quiet.ID], restored.GroupList.Single(x => x.ID == First.ID).BlockIDList);
        Assert.False(restored.TryGetGroup(Second.ID, out _));
    }

    [Fact]
    public void Library_Restore_UnknownEntry_IsTheSameLibrary()
    {
        Library library = Sample();

        Assert.Same(library, library.Restore(Guid.NewGuid()));
    }

    [Fact]
    public void Library_WithTrashEmptied_DropsTheEntries()
    {
        Library emptied = Sample().WithoutBlock(Quiet.ID).WithTrashEmptied();

        Assert.Empty(emptied.TrashList);
        Assert.Same(emptied, emptied.WithTrashEmptied());
    }

    [Fact]
    public void Library_RoundTrip_KeepsABlockThatTwoGroupsUse()
    {
        Library library = Sample().WithoutColor(Blue.ID);
        JsonSerializerOptions options = new()
        {
            WriteIndented = true,
            ReferenceHandler = ReferenceHandler.Preserve,
            Converters = { new JsonStringEnumConverter(), new BaseTypeJsonConverter(new FakeBaseTypeCatalog(new([], []))) }
        };

        Library? read = JsonSerializer.Deserialize<Library>(JsonSerializer.Serialize(library, options), options);

        Assert.NotNull(read);
        Assert.Equal(library.BlockList.Select(x => x.ID), read.BlockList.Select(x => x.ID));
        Assert.Equal([Loud.ID, Quiet.ID], read.GroupList.Single(x => x.ID == First.ID).BlockIDList);
        Assert.Equal([Loud.ID], read.GroupList.Single(x => x.ID == Second.ID).BlockIDList);
        Assert.Equal(Red.ID, read.BlockList.Single(x => x.ID == Loud.ID).ColorIDOf(FilterKeywordEnum.SetTextColor));
        Assert.Equal(library.FilterList.Select(x => x.GroupRefList.Select(r => (r.GroupID, r.IsEnabled))), read.FilterList.Select(x => x.GroupRefList.Select(r => (r.GroupID, r.IsEnabled))));
        Assert.Equal(Blue.ID, read.TrashList.Single().Color!.ID);
        Assert.Equal(FilterColorTypeEnum.Text, read.TrashList.Single().ColorType);
    }
}
