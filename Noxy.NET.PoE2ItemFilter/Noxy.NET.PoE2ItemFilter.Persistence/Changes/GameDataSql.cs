using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Persistence.Extensions;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Changes;

// A change as the statements the database runs. What the ledger does in memory, these do in the tables.
public static class GameDataSql
{
    public static IReadOnlyList<string> Of(GameDataChange change)
    {
        return change switch
        {
            GameDataAddChange add => Add(add),
            GameDataRenameChange rename => [$"UPDATE Terms SET Name = {Text(rename.NameNew)} WHERE {Current(rename.Name)};"],
            GameDataDeprecateChange deprecate => [Deprecate(deprecate)],
            GameDataMarkUndroppableChange undroppable => [$"UPDATE Terms SET IsDroppable = 0 WHERE {Current(undroppable.Name)};"],
            GameDataMoveCategoryChange move => MoveCategory(move),
            _ => throw new InvalidOperationException($"There is no statement for the change {change.GetType().Name}.")
        };
    }

    private static IReadOnlyList<string> Add(GameDataAddChange change)
    {
        string id = Text(GameTermKindEnum.BaseType.ToTermID(change.IDSource ?? change.Name).ToString().ToUpperInvariant());
        string category = Text(change.Category);

        return
        [
            $"INSERT INTO Terms (ID, Kind, Name) SELECT {id}, {Kind}, {Text(change.Name)} WHERE NOT EXISTS (SELECT 1 FROM Terms WHERE {Current(change.Name)});",
            $"INSERT INTO Categories (Name, Position) SELECT {category}, (SELECT COALESCE(MAX(Position), -1) + 1 FROM Categories) WHERE NOT EXISTS (SELECT 1 FROM Categories WHERE Name = {category});",
            $"INSERT INTO CategoryTerms (CategoryName, TermID, Position) SELECT {category}, (SELECT ID FROM Terms WHERE {Current(change.Name)}), (SELECT COALESCE(MAX(Position), -1) + 1 FROM CategoryTerms WHERE CategoryName = {category});"
        ];
    }

    // Positions stay one run of numbers: close the gap the category leaves, park it, open a gap after the other one and put it there.
    private static IReadOnlyList<string> MoveCategory(GameDataMoveCategoryChange change)
    {
        string category = Text(change.Category);
        string after = Text(change.After);

        return
        [
            $"UPDATE Categories SET Position = Position - 1 WHERE Position > (SELECT Position FROM Categories WHERE Name = {category});",
            $"UPDATE Categories SET Position = -1 WHERE Name = {category};",
            $"UPDATE Categories SET Position = Position + 1 WHERE Position > (SELECT Position FROM Categories WHERE Name = {after});",
            $"UPDATE Categories SET Position = (SELECT Position FROM Categories WHERE Name = {after}) + 1 WHERE Name = {category};"
        ];
    }

    private static string Deprecate(GameDataDeprecateChange change)
    {
        string replacedBy = change.ReplacedBy is null ? "NULL" : $"(SELECT ID FROM Terms WHERE {Current(change.ReplacedBy)})";

        return $"UPDATE Terms SET RemovedInPatch = {Text(change.Patch)}, ReplacedByID = {replacedBy} WHERE {Current(change.Name)};";
    }

    private static string Kind => Text(nameof(GameTermKindEnum.BaseType));

    private static string Current(string name) => $"Name = {Text(name)} AND Kind = {Kind} AND RemovedInPatch IS NULL";

    private static string Text(string value) => $"'{value.Replace("'", "''")}'";
}
