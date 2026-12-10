using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the app says about an item a patch took away: whether it is outdated, what stands in for it, and the words of the tooltip.
public class GameDataTest
{
    private static readonly GameTerm Warden = new(Guid.NewGuid(), GameTermKindEnum.BaseType, "Warden Bow");
    private static readonly GameTerm Old = new(Guid.NewGuid(), GameTermKindEnum.BaseType, "Old Bow", "0.5", Warden.ID);
    private static readonly GameTerm Older = new(Guid.NewGuid(), GameTermKindEnum.BaseType, "Older Bow", "0.4", Old.ID);
    private static readonly GameTerm Relic = new(Guid.NewGuid(), GameTermKindEnum.BaseType, "Relic", "0.5");

    private static readonly Guid LoopA = Guid.NewGuid();
    private static readonly Guid LoopB = Guid.NewGuid();

    private static readonly GameData Data = new(
        [Warden, Old, Older, Relic, new(LoopA, GameTermKindEnum.BaseType, "A", "0.5", LoopB), new(LoopB, GameTermKindEnum.BaseType, "B", "0.5", LoopA)],
        [new GameCategory("Bows", [Warden.ID, Old.ID, Older.ID])]);

    [Fact]
    public void Get_GivesTheSameModelEveryTime()
    {
        Assert.Same(Data.Get(Warden.ID), Data.Get(Warden.ID));
        Assert.Equal("Warden Bow", Data.Get(Warden.ID).Name);
    }

    [Fact]
    public void ABaseType_IsOutdatedWhenRemovedOrUnknownOnly()
    {
        Assert.False(Data.Get(Warden.ID).IsOutdated);
        Assert.True(Data.Get(Old.ID).IsOutdated);
        Assert.True(Data.Get(Guid.NewGuid()).IsOutdated);
    }

    [Fact]
    public void Replacement_IsTheCurrentEndOfTheChain()
    {
        Assert.Same(Data.Get(Warden.ID), Data.Get(Older.ID).Replacement);
    }

    [Fact]
    public void Replacement_IsNullWithoutACurrentEndOfTheChain()
    {
        Assert.Null(Data.Get(Relic.ID).Replacement);
        Assert.Null(Data.Get(LoopA).Replacement);
        Assert.Null(Data.Get(Warden.ID).Replacement);
        Assert.Null(Data.Get(Guid.NewGuid()).Replacement);
    }

    [Fact]
    public void Notice_NamesTheNewestReplacementAndThePatchThatRemovedTheItem()
    {
        Assert.Equal("Older Bow was replaced by Warden Bow in patch 0.4.", Data.Get(Older.ID).Notice);
    }

    [Fact]
    public void Notice_SaysRemovedWhenNothingStandsInForIt()
    {
        Assert.Equal("Relic was removed from the game in patch 0.5.", Data.Get(Relic.ID).Notice);
        Assert.Equal("A was removed from the game in patch 0.5.", Data.Get(LoopA).Notice);
    }

    [Fact]
    public void AnUnknownId_StillGivesAModelThatSaysSo()
    {
        Guid id = Guid.NewGuid();
        BaseType unknown = Data.Get(id);

        Assert.Equal(id, unknown.ID);
        Assert.Equal("Unknown item", unknown.Name);
        Assert.Equal("This item is not in the game data.", unknown.Notice);
    }

    [Fact]
    public void ACurrentBaseType_HasNoNotice()
    {
        Assert.Null(Data.Get(Warden.ID).Notice);
    }

    [Fact]
    public void Categories_HoldTheModelsInTheirOrder()
    {
        BaseTypeCategory category = Assert.Single(Data.BaseTypeCategoryList);

        Assert.Equal("Bows", category.Name);
        Assert.Equal([Data.Get(Warden.ID), Data.Get(Old.ID), Data.Get(Older.ID)], category.BaseTypeList);
    }
}
