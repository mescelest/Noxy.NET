using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Shared.UI.Enums;

namespace Noxy.NET.MediaPlayer.Maui.Models;

// The arrow of a sort header: the direction the table is sorted in by that column, or none.
public static class TableSortDirection
{
    public static SortDirectionEnum Of<TColumn>(TableSort<TColumn> sort, TColumn column) where TColumn : struct, Enum
    {
        if (sort.IsAscending(column)) return SortDirectionEnum.Ascending;

        return sort.IsDescending(column) ? SortDirectionEnum.Descending : SortDirectionEnum.None;
    }
}
