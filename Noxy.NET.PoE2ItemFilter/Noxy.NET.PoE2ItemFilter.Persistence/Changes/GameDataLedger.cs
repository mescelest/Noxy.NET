using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Persistence.Extensions;

namespace Noxy.NET.PoE2ItemFilter.Persistence.Changes;

// The changes of the patches applied in memory. It refuses what the database would let through without a word, such as a change that names a base type that is not there.
public sealed class GameDataLedger
{
    private readonly Dictionary<Guid, GameTerm> _termMap = [];
    private readonly List<(string Name, List<Guid> TermIDList)> _categoryList = [];

    public GameData ToGameData() => new(_termMap.Values, [.. _categoryList.Select(x => new GameCategory(x.Name, [.. x.TermIDList]))]);

    public void Apply(GameDataChange change)
    {
        switch (change)
        {
            case GameDataAddChange add:
                Add(add);
                break;
            case GameDataRenameChange rename:
                Rename(rename);
                break;
            case GameDataDeprecateChange deprecate:
                Deprecate(deprecate);
                break;
            case GameDataMarkUndroppableChange undroppable:
                MarkUndroppable(undroppable);
                break;
            case GameDataMoveCategoryChange move:
                MoveCategory(move);
                break;
            default:
                throw new InvalidOperationException($"The ledger does not know the change {change.GetType().Name}.");
        }
    }

    private void Add(GameDataAddChange change)
    {
        GameTerm term = FindCurrent(change.Name) ?? Create(change);

        int index = _categoryList.FindIndex(x => x.Name == change.Category);
        if (index == -1)
        {
            _categoryList.Add((change.Category, [term.ID]));
            return;
        }

        if (_categoryList[index].TermIDList.Contains(term.ID)) throw new InvalidOperationException($"\"{change.Name}\" is already in the category \"{change.Category}\".");

        _categoryList[index].TermIDList.Add(term.ID);
    }

    private void MarkUndroppable(GameDataMarkUndroppableChange change)
    {
        GameTerm term = RequireCurrent(change.Name);
        _termMap[term.ID] = term with { IsDroppable = false };
    }

    private void MoveCategory(GameDataMoveCategoryChange change)
    {
        if (change.Category == change.After) throw new InvalidOperationException($"The category \"{change.Category}\" cannot be moved after itself.");

        int index = RequireCategory(change.Category);
        (string Name, List<Guid> TermIDList) category = _categoryList[index];
        _categoryList.RemoveAt(index);
        _categoryList.Insert(RequireCategory(change.After) + 1, category);
    }

    private int RequireCategory(string name)
    {
        int index = _categoryList.FindIndex(x => x.Name == name);
        return index == -1 ? throw new InvalidOperationException($"There is no category \"{name}\" at this point.") : index;
    }

    private GameTerm Create(GameDataAddChange change)
    {
        GameTerm term = new(GameTermKindEnum.BaseType.ToTermID(change.IDSource ?? change.Name), GameTermKindEnum.BaseType, change.Name);
        if (!_termMap.TryAdd(term.ID, term)) throw new InvalidOperationException($"\"{change.Name}\" gets the ID of \"{_termMap[term.ID].Name}\": give it an idSource of its own.");

        return term;
    }

    private void Rename(GameDataRenameChange change)
    {
        GameTerm term = RequireCurrent(change.Name);
        if (FindCurrent(change.NameNew) is not null) throw new InvalidOperationException($"\"{change.Name}\" cannot be renamed: there is a \"{change.NameNew}\" already.");

        _termMap[term.ID] = term with { Name = change.NameNew };
    }

    private void Deprecate(GameDataDeprecateChange change)
    {
        GameTerm term = RequireCurrent(change.Name);
        Guid? replacedByID = change.ReplacedBy is null ? null : RequireCurrent(change.ReplacedBy).ID;
        if (replacedByID == term.ID) throw new InvalidOperationException($"\"{change.Name}\" cannot replace itself.");

        _termMap[term.ID] = term with { RemovedInPatch = change.Patch, ReplacedByID = replacedByID };
    }

    private GameTerm? FindCurrent(string name) => _termMap.Values.FirstOrDefault(x => !x.IsRemoved && x.Name == name);

    private GameTerm RequireCurrent(string name) => FindCurrent(name) ?? throw new InvalidOperationException($"There is no base type \"{name}\" in the game data at this point.");
}
