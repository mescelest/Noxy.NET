namespace Noxy.NET.MediaPlayer.Presentation.Models;

// How a table of a page is sorted: by one column, ascending or descending, or not at all (the order the server sent). A click on a header goes ascending, descending, then back to no sort; a click on another column starts that one ascending.
public sealed record TableSort<TColumn>(TColumn? Column, bool Descending) where TColumn : struct, Enum
{
    public static TableSort<TColumn> None { get; } = new(null, false);

    public static TableSort<TColumn> Of(TColumn column, bool descending) => new(column, descending);

    public TableSort<TColumn> Clicked(TColumn column)
    {
        if (!IsOn(column)) return Of(column, false);

        return Descending ? None : Of(column, true);
    }

    public bool IsAscending(TColumn column) => IsOn(column) && !Descending;

    public bool IsDescending(TColumn column) => IsOn(column) && Descending;

    // The list in the order of the sort. The sort is stable: rows that are equal in the column keep the order they came in. The caller gives the comparer of each column.
    public IEnumerable<T> Apply<T>(IEnumerable<T> source, Func<TColumn, IComparer<T>> comparerOf)
    {
        if (Column is not { } column) return source;

        IComparer<T> comparer = comparerOf(column);

        return Descending ? source.OrderByDescending(x => x, comparer) : source.OrderBy(x => x, comparer);
    }

    private bool IsOn(TColumn column) => Column is { } current && EqualityComparer<TColumn>.Default.Equals(current, column);
}
