using Fluxor;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

// These change the colors of the filter only: a rule keeps the color it holds.
public static class ColorReducers
{
    [ReducerMethod]
    public static FilterState ReduceAddColor(FilterState state, AddColorAction action)
    {
        return With(state, action.Type, [.. state.Filter.GetColorList(action.Type), new FilterColor()]);
    }

    [ReducerMethod]
    public static FilterState ReduceRenameColor(FilterState state, RenameColorAction action)
    {
        return Change(state, action.Type, action.ColorID, color => color with { Name = action.Name });
    }

    [ReducerMethod]
    public static FilterState ReduceSetColorValue(FilterState state, SetColorValueAction action)
    {
        return Change(state, action.Type, action.ColorID, color => color with { Red = action.Red, Green = action.Green, Blue = action.Blue, Alpha = action.Alpha });
    }

    [ReducerMethod]
    public static FilterState ReduceCloneColor(FilterState state, CloneColorAction action)
    {
        IReadOnlyList<FilterColor> list = state.Filter.GetColorList(action.Type);
        if (list.FirstOrDefault(x => x.ID == action.ColorID) is not { } color) return state;

        return With(state, action.Type, [.. list, color with { ID = Guid.NewGuid() }]);
    }

    [ReducerMethod]
    public static FilterState ReduceRemoveColor(FilterState state, RemoveColorAction action)
    {
        IReadOnlyList<FilterColor> list = state.Filter.GetColorList(action.Type);
        if (list.All(x => x.ID != action.ColorID)) return state;

        return With(state, action.Type, list.Where(x => x.ID != action.ColorID));
    }

    private static FilterState With(FilterState state, FilterColorTypeEnum type, IEnumerable<FilterColor> list) => state.WithFilter(state.Filter.WithColorList(type, list));

    // The color of that ID changed where it is. A change to what it is already is no change.
    private static FilterState Change(FilterState state, FilterColorTypeEnum type, Guid colorID, Func<FilterColor, FilterColor> change)
    {
        IReadOnlyList<FilterColor> list = state.Filter.GetColorList(type);
        if (list.FirstOrDefault(x => x.ID == colorID) is not { } color) return state;

        FilterColor changed = change(color);

        return changed == color ? state : With(state, type, list.Select(x => ReferenceEquals(x, color) ? changed : x));
    }
}
