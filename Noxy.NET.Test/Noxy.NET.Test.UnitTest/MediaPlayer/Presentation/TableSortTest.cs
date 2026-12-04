using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class TableSortTest
{
    private enum Column
    {
        Name,
        Size
    }

    private static List<int> Sorted(TableSort<Column> sort, params int[] values)
    {
        return [.. sort.Apply(values, _ => Comparer<int>.Default)];
    }

    [Fact]
    public void None_KeepsTheOrderItWasGiven()
    {
        Assert.Equal([3, 1, 2], Sorted(TableSort<Column>.None, 3, 1, 2));
    }

    [Fact]
    public void Clicked_CyclesAscendingDescendingNone()
    {
        TableSort<Column> ascending = TableSort<Column>.None.Clicked(Column.Name);
        TableSort<Column> descending = ascending.Clicked(Column.Name);
        TableSort<Column> none = descending.Clicked(Column.Name);

        Assert.True(ascending.IsAscending(Column.Name));
        Assert.True(descending.IsDescending(Column.Name));
        Assert.Null(none.Column);
        Assert.False(none.IsAscending(Column.Name) || none.IsDescending(Column.Name));
    }

    [Fact]
    public void Clicked_ADifferentColumnStartsAscending()
    {
        TableSort<Column> sort = TableSort<Column>.None.Clicked(Column.Name).Clicked(Column.Name).Clicked(Column.Size);

        Assert.True(sort.IsAscending(Column.Size));
        Assert.False(sort.IsAscending(Column.Name) || sort.IsDescending(Column.Name));
    }

    [Fact]
    public void Apply_SortsAscendingAndDescending()
    {
        Assert.Equal([1, 2, 3], Sorted(TableSort<Column>.Of(Column.Name, false), 3, 1, 2));
        Assert.Equal([3, 2, 1], Sorted(TableSort<Column>.Of(Column.Name, true), 3, 1, 2));
    }

    [Fact]
    public void Apply_UsesTheComparerOfTheSortedColumn()
    {
        TableSort<Column> sort = TableSort<Column>.Of(Column.Size, false);
        int[] values = [1, 2, 3];

        // Size sorts the other way round, so the comparer is the one of the column asked for.
        List<int> result = [.. sort.Apply(values, column => column == Column.Size ? Comparer<int>.Create((a, b) => b.CompareTo(a)) : Comparer<int>.Default)];

        Assert.Equal([3, 2, 1], result);
    }

    [Fact]
    public void Apply_IsStable_TiesKeepTheOrderTheyCameIn()
    {
        (string Name, int Rank)[] values = [("b", 1), ("a", 1), ("c", 0)];
        TableSort<Column> sort = TableSort<Column>.Of(Column.Size, false);

        List<string> result = [.. sort.Apply(values, _ => Comparer<(string Name, int Rank)>.Create((x, y) => x.Rank.CompareTo(y.Rank))).Select(x => x.Name)];

        Assert.Equal(["c", "b", "a"], result);
    }
}
