using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// The base types chosen in the dialog, kept apart from the block until the user applies them: closing the dialog any other way leaves the block as it was.
public sealed class BaseTypeDraft
{
    private static string CategoryUnknown => PresentationTexts.Unknown;

    // What the block held when the dialog opened: an outdated item is offered only from here.
    private readonly HashSet<BaseType> _original;

    public HashSet<BaseType> Selected { get; }

    // Only the base types that contain this text are offered; empty or blank offers all.
    public string? Search { get; set; }

    public BaseTypeDraft(IEnumerable<BaseType> selected)
    {
        _original = [.. selected];
        Selected = [.. _original];
    }

    public bool IsSelected(BaseType baseType) => Selected.Contains(baseType);

    public int CountSelected(IEnumerable<BaseType> baseTypeList) => baseTypeList.Count(Selected.Contains);

    public void Toggle(BaseType baseType, bool isSelected)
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

    // Selecting leaves outdated items as they are: they can be kept or ticked one by one, not picked up in bulk.
    public void SetAll(IEnumerable<BaseType> baseTypeList, bool isSelected)
    {
        foreach (BaseType baseType in baseTypeList.Where(x => !isSelected || !x.IsOutdated))
        {
            Toggle(baseType, isSelected);
        }
    }

    public void Reset() => Selected.Clear();

    // The removed item gives its place to what replaced it. Without a replacement it stays.
    public void Swap(BaseType baseType)
    {
        if (baseType.Replacement is { } replacement && Selected.Remove(baseType)) Selected.Add(replacement);
    }

    // The categories with the base types the dialog offers: those that match the search, without outdated ones the block does not use. Items the game data has never heard of come last. A category with nothing is left out.
    public IReadOnlyList<BaseTypeCategory> Filter(GameData data)
    {
        BaseTypeCategory unknown = new(CategoryUnknown, [.. _original.Where(x => data.Find(x.ID) is null)]);

        return
        [
            .. data.BaseTypeCategoryList.Append(unknown)
                .Select(category => category with { BaseTypeList = [.. category.BaseTypeList.Where(IsOffered)] })
                .Where(category => category.BaseTypeList.Count > 0)
        ];
    }

    private bool IsOffered(BaseType baseType)
    {
        if (baseType.IsOutdated && !_original.Contains(baseType)) return false;

        return string.IsNullOrWhiteSpace(Search) || baseType.Name.Contains(Search, StringComparison.OrdinalIgnoreCase);
    }
}
