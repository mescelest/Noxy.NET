namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The base types chosen in the dialog, kept apart from the block until the user applies them: closing the dialog any other way leaves the block as it was.
public sealed class BaseTypeDraft
{
    public HashSet<string> Selected { get; }

    // Only the base types that contain this text are offered; empty or blank offers all.
    public string? Search { get; set; }

    public BaseTypeDraft(IEnumerable<string> selected)
    {
        Selected = [.. selected];
    }

    public bool IsSelected(string baseType) => Selected.Contains(baseType);

    public int CountSelected(IEnumerable<string> baseTypeList) => baseTypeList.Count(Selected.Contains);

    public void Toggle(string baseType, bool isSelected)
    {
        if (isSelected)
        {
            Selected.Add(baseType);
        }
        else
        {
            Selected.Remove(baseType);
        }
    }

    public void SetAll(IEnumerable<string> baseTypeList, bool isSelected)
    {
        foreach (string baseType in baseTypeList)
        {
            Toggle(baseType, isSelected);
        }
    }

    public void Reset() => Selected.Clear();

    // The categories of the catalog with the base types that match the search; a category with none is left out.
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Filter(IReadOnlyDictionary<string, IReadOnlyList<string>> catalog)
    {
        if (string.IsNullOrWhiteSpace(Search)) return catalog;

        Dictionary<string, IReadOnlyList<string>> result = [];
        foreach ((string category, IReadOnlyList<string> baseTypeList) in catalog)
        {
            List<string> matchList = [.. baseTypeList.Where(x => x.Contains(Search, StringComparison.OrdinalIgnoreCase))];
            if (matchList.Count > 0) result[category] = matchList;
        }

        return result;
    }
}
