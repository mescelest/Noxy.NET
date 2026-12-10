using System.Reflection;
using Microsoft.EntityFrameworkCore.Migrations;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Persistence;
using Noxy.NET.PoE2ItemFilter.Persistence.Changes;
using Noxy.NET.PoE2ItemFilter.Persistence.Migrations;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// A small game with a patch behind it, for what the real data cannot show yet: removed items.
public static class SampleGameData
{
    public static readonly GameTerm WardenTerm = Term("Warden Bow");
    private static readonly GameTerm ShortTerm = Term("Shortbow");
    private static readonly GameTerm OldTerm = Term("Old Bow") with { RemovedInPatch = "0.5", ReplacedByID = WardenTerm.ID };
    private static readonly GameTerm RelicTerm = Term("Old Relic") with { RemovedInPatch = "0.5" };
    private static readonly GameTerm OrbTerm = Term("Chaos Orb");

    public static readonly GameData Data = new(
        [WardenTerm, ShortTerm, OldTerm, RelicTerm, OrbTerm],
        [new GameCategory("Bows", [WardenTerm.ID, ShortTerm.ID, OldTerm.ID]), new GameCategory("Relics", [RelicTerm.ID]), new GameCategory("Currency", [OrbTerm.ID])]);

    public static readonly BaseType Warden = Data.Get(WardenTerm.ID);
    public static readonly BaseType Short = Data.Get(ShortTerm.ID);
    public static readonly BaseType Old = Data.Get(OldTerm.ID);
    public static readonly BaseType Relic = Data.Get(RelicTerm.ID);
    public static readonly BaseType Orb = Data.Get(OrbTerm.ID);

    // The data as the app had it when the database was made. Tests about the real names use this, so a later patch does not change what they see.
    private static readonly Lazy<GameData> SeedData = new(() => Replay(new BaseTypes().GetChangeList()));

    public static GameData Seed => SeedData.Value;

    public static BaseType SeedBaseType(string name) => Seed.Get(Assert.Single(Seed.TermList, x => x.Name == name).ID);

    // Every patch in the app, in the order the database runs them.
    public static List<GameDataMigration> PatchList() =>
    [
        .. typeof(BaseTypeCatalog).Assembly.GetTypes()
            .Where(x => x.IsSubclassOf(typeof(GameDataMigration)) && !x.IsAbstract)
            .OrderBy(x => x.GetCustomAttribute<MigrationAttribute>()!.Id, StringComparer.Ordinal)
            .Select(x => (GameDataMigration)Activator.CreateInstance(x)!)
    ];

    public static GameData Replay(IEnumerable<GameDataChange> changeList)
    {
        GameDataLedger ledger = new();
        foreach (GameDataChange change in changeList) ledger.Apply(change);

        return ledger.ToGameData();
    }

    private static GameTerm Term(string name) => new(Guid.NewGuid(), GameTermKindEnum.BaseType, name);
}
