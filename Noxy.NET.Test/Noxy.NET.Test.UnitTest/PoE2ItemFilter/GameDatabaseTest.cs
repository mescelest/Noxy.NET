using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Persistence;
using Noxy.NET.PoE2ItemFilter.Persistence.Changes;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// The database file the app builds on the user's machine.
public sealed class GameDatabaseTest : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("magpie-gamedata-");

    private string PathDatabase => Path.Combine(_folder.FullName, "gamedata.db");

    public void Dispose() => _folder.Delete(recursive: true);

    private static void AssertSameData(GameData expected, GameData actual)
    {
        Assert.Equal(expected.TermList.OrderBy(x => x.ID), actual.TermList.OrderBy(x => x.ID));
        Assert.Equal(expected.CategoryList.Select(x => x.Name), actual.CategoryList.Select(x => x.Name));
        Assert.Equal(expected.CategoryList.SelectMany(x => x.TermIDList), actual.CategoryList.SelectMany(x => x.TermIDList));
    }

    // A patch without its [DbContext] attribute is one the database never runs.
    [Fact]
    public void NewDatabase_HoldsEveryPatch()
    {
        GameData expected = SampleGameData.Replay(SampleGameData.PatchList().SelectMany(x => x.GetChangeList()));

        AssertSameData(expected, new BaseTypeCatalog(PathDatabase).Data);
    }

    [Fact]
    public void SecondStart_AddsNothing()
    {
        GameData first = new BaseTypeCatalog(PathDatabase).Data;
        GameData second = new BaseTypeCatalog(PathDatabase).Data;

        Assert.Equal(first.TermList.Count(), second.TermList.Count());
        Assert.Equal(first.CategoryList.Sum(x => x.TermIDList.Count), second.CategoryList.Sum(x => x.TermIDList.Count));
    }

    [Fact]
    public void DamagedFile_IsRebuilt()
    {
        File.WriteAllText(PathDatabase, "not a database, but long enough that SQLite reads it as a header and refuses it: " + new string('x', 200));

        Assert.NotEmpty(new BaseTypeCatalog(PathDatabase).Data.CategoryList);
    }

    // Closing the app while it builds the database leaves the lock of the migration behind; EF would wait for it for ever.
    [Fact]
    public async Task LockLeftByAnInterruptedStart_DoesNotStopTheNextOne()
    {
        using (SqliteConnection connection = new($"Data Source={PathDatabase};Pooling=False"))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = """CREATE TABLE "__EFMigrationsLock" ("Id" INTEGER NOT NULL PRIMARY KEY, "Timestamp" TEXT NOT NULL); INSERT INTO "__EFMigrationsLock" VALUES (1, '2026-12-10 00:00:00');""";
            command.ExecuteNonQuery();
        }

        Task<GameData> load = Task.Run(() => new BaseTypeCatalog(PathDatabase).Data, TestContext.Current.CancellationToken);

        GameData data = await load.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        Assert.NotEmpty(data.CategoryList);
    }

    [Fact]
    public void PatchSql_MatchesTheLedger()
    {
        _ = new BaseTypeCatalog(PathDatabase).Data;

        GameDataChangeList patch = new();
        // Names of its own, so no real patch can get in its way.
        patch.Add("Weapons: Bows", "Test's Bow");
        patch.Add("A new category", "Test's Bow");
        patch.MoveCategory("A new category", after: "Weapons: Bows");
        patch.Rename("Test's Bow", "Test's Longbow");
        patch.Add("Weapons: Bows", "Test's Old Bow");
        patch.Add("Weapons: Bows", "Test's Relic");
        patch.Deprecate("Test's Old Bow", "9.9", "Test's Longbow");
        patch.Deprecate("Test's Relic", "9.9");
        patch.MarkUndroppable("Test's Longbow");

        using (GameDataContext context = new(new DbContextOptionsBuilder<GameDataContext>().UseSqlite($"Data Source={PathDatabase};Pooling=False").Options))
        {
            foreach (string statement in patch.ChangeList.SelectMany(GameDataSql.Of))
            {
                context.Database.ExecuteSqlRaw(statement.Replace("{", "{{").Replace("}", "}}"));
            }
        }

        GameData expected = SampleGameData.Replay(SampleGameData.PatchList().SelectMany(x => x.GetChangeList()).Concat(patch.ChangeList));

        AssertSameData(expected, new BaseTypeCatalog(PathDatabase).Data);
    }
}
