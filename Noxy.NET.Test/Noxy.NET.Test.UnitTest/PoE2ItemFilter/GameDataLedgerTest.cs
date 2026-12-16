using Noxy.NET.Shared.Extensions;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Persistence.Changes;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// A patch is a list of changes written by hand: the ledger is where a mistake in one shows itself, before the SQL silently changes nothing.
public class GameDataLedgerTest
{
    private static GameDataLedger Ledger(Action<GameDataChangeList> describe)
    {
        GameDataChangeList changes = new();
        describe(changes);

        GameDataLedger ledger = new();
        foreach (GameDataChange change in changes.ChangeList) ledger.Apply(change);

        return ledger;
    }

    private static GameTerm Term(GameDataLedger ledger, string name) => Assert.Single(ledger.ToGameData().TermList, x => x.Name == name);

    [Fact]
    public void Add_GivesTheIdFromKindAndName()
    {
        GameDataLedger ledger = Ledger(x => x.Add("Bows", "Storm Bow"));

        Assert.Equal("BaseType:Storm Bow".ToDeterministicGuid(), Term(ledger, "Storm Bow").ID);
    }

    [Fact]
    public void Add_SameNameInAnotherCategory_IsOneTerm()
    {
        GameData data = Ledger(x =>
        {
            x.Add("Bows", "Storm Bow");
            x.Add("Favourites", "Storm Bow");
        }).ToGameData();

        GameTerm term = Assert.Single(data.TermList);
        Assert.Equal(["Bows", "Favourites"], data.CategoryList.Select(c => c.Name));
        Assert.All(data.CategoryList, c => Assert.Equal([term.ID], c.TermIDList));
    }

    [Fact]
    public void Add_SameNameInSameCategory_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Ledger(x =>
        {
            x.Add("Bows", "Storm Bow");
            x.Add("Bows", "Storm Bow");
        }));
    }

    [Fact]
    public void Rename_KeepsTheId()
    {
        GameDataLedger ledger = Ledger(x =>
        {
            x.Add("Bows", "Crude Bow");
            x.Rename("Crude Bow", "Rough Bow");
        });

        Assert.Equal("BaseType:Crude Bow".ToDeterministicGuid(), Term(ledger, "Rough Bow").ID);
    }

    [Fact]
    public void Deprecate_KeepsTheTermAndSetsReplacement()
    {
        GameDataLedger ledger = Ledger(x =>
        {
            x.Add("Bows", "Old Bow");
            x.Add("Bows", "Warden Bow");
            x.Deprecate("Old Bow", "0.5", "Warden Bow");
        });

        GameTerm old = Term(ledger, "Old Bow");
        Assert.Equal("0.5", old.RemovedInPatch);
        Assert.Equal(Term(ledger, "Warden Bow").ID, old.ReplacedByID);
        Assert.Contains(old.ID, ledger.ToGameData().CategoryList[0].TermIDList);
    }

    [Fact]
    public void Deprecate_MissingName_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Ledger(x => x.Deprecate("Old Bow", "0.5")));
    }

    [Fact]
    public void Deprecate_MissingReplacement_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Ledger(x =>
        {
            x.Add("Bows", "Old Bow");
            x.Deprecate("Old Bow", "0.5", "Warden Bow");
        }));
    }

    [Fact]
    public void Add_ReusedName_ThrowsWithoutIdSource_AndWorksWithIt()
    {
        static void Renamed(GameDataChangeList x)
        {
            x.Add("Bows", "Crude Bow");
            x.Rename("Crude Bow", "Rough Bow");
        }

        Assert.Throws<InvalidOperationException>(() => Ledger(x =>
        {
            Renamed(x);
            x.Add("Bows", "Crude Bow");
        }));

        GameDataLedger ledger = Ledger(x =>
        {
            Renamed(x);
            x.Add("Bows", "Crude Bow", idSource: "Crude Bow 2");
        });

        Assert.Equal("BaseType:Crude Bow 2".ToDeterministicGuid(), Term(ledger, "Crude Bow").ID);
    }

    [Fact]
    public void MarkUndroppable_KeepsTheTermCurrent()
    {
        GameDataLedger ledger = Ledger(x =>
        {
            x.Add("Omens", "Omen of Chaotic Rarity");
            x.Add("Omens", "Omen of Light");
            x.MarkUndroppable("Omen of Chaotic Rarity");
        });

        GameTerm omen = Term(ledger, "Omen of Chaotic Rarity");
        Assert.False(omen.IsDroppable);
        Assert.False(omen.IsRemoved);
        Assert.True(Term(ledger, "Omen of Light").IsDroppable);
    }

    [Fact]
    public void MarkUndroppable_MissingName_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Ledger(x => x.MarkUndroppable("Omen of Chaotic Rarity")));
    }

    [Fact]
    public void MoveCategory_PutsItRightAfterTheOther()
    {
        GameData data = Ledger(x =>
        {
            x.Add("Bows", "Storm Bow");
            x.Add("Maces", "Club");
            x.Add("Daggers", "Knife");
            x.MoveCategory("Daggers", after: "Bows");
        }).ToGameData();

        Assert.Equal(["Bows", "Daggers", "Maces"], data.CategoryList.Select(c => c.Name));

        data = Ledger(x =>
        {
            x.Add("Bows", "Storm Bow");
            x.Add("Maces", "Club");
            x.Add("Daggers", "Knife");
            x.MoveCategory("Bows", after: "Daggers");
        }).ToGameData();

        Assert.Equal(["Maces", "Daggers", "Bows"], data.CategoryList.Select(c => c.Name));
    }

    [Fact]
    public void MoveCategory_MissingCategory_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Ledger(x =>
        {
            x.Add("Bows", "Storm Bow");
            x.MoveCategory("Daggers", after: "Bows");
        }));
        Assert.Throws<InvalidOperationException>(() => Ledger(x =>
        {
            x.Add("Bows", "Storm Bow");
            x.MoveCategory("Bows", after: "Daggers");
        }));
    }

    [Fact]
    public void EveryMigration_ReplaysCleanly()
    {
        GameData data = SampleGameData.Replay(SampleGameData.PatchList().SelectMany(x => x.GetChangeList()));

        Assert.NotEmpty(data.CategoryList);
    }
}
