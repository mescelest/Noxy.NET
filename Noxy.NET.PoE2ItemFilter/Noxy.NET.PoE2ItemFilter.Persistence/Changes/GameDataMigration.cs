using Microsoft.EntityFrameworkCore.Migrations;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Changes;

// A patch of the game: a migration that is written as a list of changes. A new one needs the attributes [DbContext(typeof(GameDataContext))] and [Migration("yyyyMMddHHmmss_Name")].
public abstract class GameDataMigration : Migration
{
    protected abstract void Describe(GameDataChangeList changes);

    public IReadOnlyList<GameDataChange> GetChangeList()
    {
        GameDataChangeList changes = new();
        Describe(changes);

        return changes.ChangeList;
    }

    protected sealed override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (string statement in GetChangeList().SelectMany(GameDataSql.Of))
        {
            migrationBuilder.Sql(statement);
        }
    }

    // The database holds nothing of the user's: it is built again from nothing, never wound back.
    protected sealed override void Down(MigrationBuilder migrationBuilder) => throw new NotSupportedException("A patch of the game data cannot be undone: delete the database file to build it again.");
}
