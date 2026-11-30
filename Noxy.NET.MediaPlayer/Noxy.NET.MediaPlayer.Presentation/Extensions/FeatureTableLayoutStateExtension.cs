using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class FeatureTableLayoutStateExtension
{
    extension(FeatureTableLayoutState state)
    {
        // The layout of a table, or the default one when the user has not changed it.
        public TableLayout LayoutOf(TableKindEnum table)
        {
            return state.LayoutMap.GetValueOrDefault(table, TableLayout.DefaultOf(table));
        }
    }
}
