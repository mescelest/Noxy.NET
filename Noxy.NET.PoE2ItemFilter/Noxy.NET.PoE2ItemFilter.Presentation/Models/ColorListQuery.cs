using System.ComponentModel;
using Noxy.NET.Shared.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models;

// What the user has asked of the colors table: a sub-tab, a search by name and a sort. With no sort the colors stay in the order of the library.
public sealed record ColorListQuery(ColorTabEnum Tab, string Search, TableSort<ColorSortEnum> Sort)
{
    public static ColorListQuery Default { get; } = new(ColorTabEnum.All, string.Empty, TableSort<ColorSortEnum>.None);

    public ColorListQuery WithTab(ColorTabEnum tab) => this with { Tab = tab };

    public ColorListQuery WithSearch(string? search) => this with { Search = search ?? string.Empty };

    public ColorListQuery WithSortClicked(ColorSortEnum sort) => this with { Sort = Sort.Clicked(sort) };

    // The type first, then the search, then the sort.
    public List<ColorListRow> Apply(IReadOnlyList<ColorListRow> rowList, string unnamed)
    {
        IEnumerable<ColorListRow> ofType = ColorTab.TypeOf(Tab) is { } type ? rowList.Where(x => x.Type == type) : rowList;
        IEnumerable<ColorListRow> shown = new NameSearch(Search).Apply(ofType, x => x.NameShown(unnamed));

        return [.. Sort.Apply(shown, column => ComparerOf(column, unnamed))];
    }

    private static IComparer<ColorListRow> ComparerOf(ColorSortEnum column, string unnamed)
    {
        return column switch
        {
            ColorSortEnum.Name => SortKey.Of<ColorListRow>(x => x.NameShown(unnamed)),
            ColorSortEnum.Usage => SortKey.Of<ColorListRow, int>(x => x.UsageCount, Comparer<int>.Default),
            ColorSortEnum.Type => SortKey.Of<ColorListRow, int>(x => (int)x.Type, Comparer<int>.Default),
            _ => throw new InvalidEnumArgumentException(nameof(column), (int)column, typeof(ColorSortEnum))
        };
    }
}
