using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class ColorReducersTest
{
    private const FilterColorTypeEnum Text = FilterColorTypeEnum.Text;

    private static readonly FilterColor One = new() { Name = "one", Red = 1, Green = 2, Blue = 3, Alpha = 4 };
    private static readonly FilterColor Two = new() { Name = "two" };
    private static readonly FilterColor Border = new() { Name = "border" };

    private static readonly FilterState State = new()
    {
        Filter = new Filter { Name = "F", GroupList = [FilterGroup.Default] }
            .WithColorList(Text, [One, Two])
            .WithColorList(FilterColorTypeEnum.Border, [Border])
    };

    private static IReadOnlyList<FilterColor> Colors(FilterState state) => state.Filter.GetColorList(Text);

    // Only the list of the edited type is another one: not the groups, not the other types.
    private static void AssertOthersUntouched(FilterState result)
    {
        Assert.Same(State.Filter.GroupList, result.Filter.GroupList);
        Assert.Same(State.Filter.GetColorList(FilterColorTypeEnum.Border), result.Filter.GetColorList(FilterColorTypeEnum.Border));
    }

    [Fact]
    public void AddColor_AddsAWhiteColorWithoutAName()
    {
        FilterState result = ColorReducers.ReduceAddColor(State, new(Text));

        FilterColor added = Colors(result)[2];
        Assert.Equal((string.Empty, 255, 255, 255, 255), (added.Name, added.Red, added.Green, added.Blue, added.Alpha));
        Assert.Same(One, Colors(result)[0]);
        AssertOthersUntouched(result);
    }

    [Fact]
    public void RenameColor_AndSetColorValue_ChangeThatColorInPlace()
    {
        FilterState renamed = ColorReducers.ReduceRenameColor(State, new(Text, One.ID, "x"));
        Assert.Equal((One.ID, "x", 1), (Colors(renamed)[0].ID, Colors(renamed)[0].Name, Colors(renamed)[0].Red));
        Assert.Same(Two, Colors(renamed)[1]);
        AssertOthersUntouched(renamed);

        FilterState valued = ColorReducers.ReduceSetColorValue(State, new(Text, One.ID, 9, 8, 7, 6));
        Assert.Equal((9, 8, 7, 6), (Colors(valued)[0].Red, Colors(valued)[0].Green, Colors(valued)[0].Blue, Colors(valued)[0].Alpha));
        AssertOthersUntouched(valued);
    }

    [Fact]
    public void CloneColor_AndRemoveColor()
    {
        FilterState cloned = ColorReducers.ReduceCloneColor(State, new(Text, One.ID));
        Assert.Equal(["one", "two", "one"], Colors(cloned).Select(x => x.Name));
        Assert.NotEqual(One.ID, Colors(cloned)[2].ID);
        AssertOthersUntouched(cloned);

        FilterState removed = ColorReducers.ReduceRemoveColor(State, new(Text, One.ID));
        Assert.Same(Two, Assert.Single(Colors(removed)));
        AssertOthersUntouched(removed);
    }

    [Fact]
    public void NothingToChange_GivesTheSameState()
    {
        Guid unknown = Guid.NewGuid();

        Assert.Same(State, ColorReducers.ReduceRenameColor(State, new(Text, One.ID, "one")));
        Assert.Same(State, ColorReducers.ReduceRenameColor(State, new(Text, unknown, "x")));
        Assert.Same(State, ColorReducers.ReduceSetColorValue(State, new(Text, One.ID, 1, 2, 3, 4)));
        Assert.Same(State, ColorReducers.ReduceSetColorValue(State, new(Text, unknown, 1, 2, 3, 4)));
        Assert.Same(State, ColorReducers.ReduceCloneColor(State, new(Text, unknown)));
        Assert.Same(State, ColorReducers.ReduceRemoveColor(State, new(Text, unknown)));
        Assert.Same(State, ColorReducers.ReduceRemoveColor(State, new(FilterColorTypeEnum.Background, One.ID)));
    }
}
