namespace Noxy.NET.PoE2ItemFilter.Persistence.Changes;

// What a patch does to the base types, in the order it is written. Names are the ones the game has at that point.
public sealed class GameDataChangeList
{
    private readonly List<GameDataChange> _changeList = [];

    public IReadOnlyList<GameDataChange> ChangeList => _changeList;

    // A new base type, or one that is already there shown in a further category too. The ID is made from the name; idSource gives another input when the name was used before by a base type that has since been renamed or removed.
    public void Add(string category, string name, string? idSource = null) => _changeList.Add(new GameDataAddChange(category, name, idSource));

    public void Rename(string name, string nameNew) => _changeList.Add(new GameDataRenameChange(name, nameNew));

    // Puts a category right after another in the picker, so related categories sit together. A new category goes last until it is moved.
    public void MoveCategory(string category, string after) => _changeList.Add(new GameDataMoveCategoryChange(category, after));

    // The environment never drops these: they are there only if a player drops them. A filter can still match them, unlike a deprecated one.
    public void MarkUndroppable(params string[] names) => _changeList.AddRange(names.Select(x => new GameDataMarkUndroppableChange(x)));

    // The game no longer has it. It is kept, so filters that use it can say so.
    public void Deprecate(string name, string patch, string? replacedBy = null) => _changeList.Add(new GameDataDeprecateChange(name, patch, replacedBy));
}
