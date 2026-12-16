using System.Collections.Concurrent;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// The names of the game as the app knows them, and the one place a base type is made from its ID.
public sealed class GameData
{
    private static string NameUnknown => DomainTexts.UnknownItem;
    private static string NoticeUnknown => DomainTexts.ThisItemIsNotInThe;

    private readonly Dictionary<Guid, GameTerm> _termMap;

    // One model for each ID, made when the data is loaded. IDs the data does not know get theirs when first asked for.
    private readonly ConcurrentDictionary<Guid, BaseType> _baseTypeMap = new();

    public GameData(IEnumerable<GameTerm> termList, IReadOnlyList<GameCategory> categoryList)
    {
        _termMap = termList.ToDictionary(x => x.ID);
        CategoryList = categoryList;

        // The current ones first: a removed one points at its replacement.
        foreach (GameTerm term in _termMap.Values.Where(x => !x.IsRemoved)) _baseTypeMap[term.ID] = new(term.ID, term.Name, isDroppable: term.IsDroppable);
        foreach (GameTerm term in _termMap.Values.Where(x => x.IsRemoved)) _baseTypeMap[term.ID] = ToRemoved(term);

        BaseTypeCategoryList = [.. categoryList.Select(x => new BaseTypeCategory(x.Name, [.. x.TermIDList.Select(Get)]))];
    }

    public IReadOnlyList<GameCategory> CategoryList { get; }

    public IReadOnlyList<BaseTypeCategory> BaseTypeCategoryList { get; }

    public IEnumerable<GameTerm> TermList => _termMap.Values;

    public GameTerm? Find(Guid id) => _termMap.GetValueOrDefault(id);

    // Every ID has a model, so a filter keeps what the game data has never heard of.
    public BaseType Get(Guid id) => _baseTypeMap.GetOrAdd(id, x => new(x, NameUnknown, NoticeUnknown));

    private BaseType ToRemoved(GameTerm term)
    {
        BaseType? replacement = FindReplacement(term) is { } found ? _baseTypeMap[found.ID] : null;
        string notice = replacement is null
            ? string.Format(DomainTexts.WasRemovedFromTheGameIn, term.Name, term.RemovedInPatch)
            : string.Format(DomainTexts.WasReplacedByInPatch, term.Name, replacement.Name, term.RemovedInPatch);

        return new(term.ID, term.Name, notice, replacement, term.IsDroppable);
    }

    // A replacement may have been replaced in turn, so the chain is followed to its end.
    // Null when the chain ends in a removed term, or when it goes round in a circle.
    private GameTerm? FindReplacement(GameTerm term)
    {
        HashSet<Guid> visited = [term.ID];

        while (term.ReplacedByID is { } next && visited.Add(next) && Find(next) is { } replacement)
        {
            if (!replacement.IsRemoved) return replacement;

            term = replacement;
        }

        return null;
    }
}
