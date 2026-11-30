using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;

public static class FeatureTableLayoutReducers
{
    [ReducerMethod]
    public static FeatureTableLayoutState ReduceChanged(FeatureTableLayoutState state, ActionTableLayoutChanged action)
    {
        return With(state, action.Table, action.Layout);
    }

    [ReducerMethod]
    public static FeatureTableLayoutState ReduceRestored(FeatureTableLayoutState state, ActionTableLayoutRestored action)
    {
        return With(state, action.Table, action.Layout);
    }

    [ReducerMethod]
    public static FeatureTableLayoutState ReduceReset(FeatureTableLayoutState state, ActionTableLayoutReset action)
    {
        return With(state, action.Table, TableLayout.DefaultOf(action.Table));
    }

    private static FeatureTableLayoutState With(FeatureTableLayoutState state, TableKindEnum table, TableLayout layout)
    {
        return state with { LayoutMap = new Dictionary<TableKindEnum, TableLayout>(state.LayoutMap) { [table] = layout } };
    }
}
