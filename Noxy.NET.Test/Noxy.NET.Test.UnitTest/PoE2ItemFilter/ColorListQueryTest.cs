using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the colors table shows: the sub-tab, the search and the sort, in that order.
public class ColorListQueryTest
{
    private const string Unnamed = "Unnamed color";

    private static ColorListRow Row(string name, FilterColorTypeEnum type = FilterColorTypeEnum.Text, int usage = 0)
    {
        return new(type, new FilterColor { Name = name }, usage);
    }

    private static List<string> NameList(ColorListQuery query, params ColorListRow[] rowList)
    {
        return [.. query.Apply(rowList, Unnamed).Select(x => x.Color.Name)];
    }

    [Fact]
    public void Default_LeavesTheRowsAsTheLibraryHasThem()
    {
        Assert.Equal(["b", "a", "c"], NameList(ColorListQuery.Default, Row("b"), Row("a", FilterColorTypeEnum.Border), Row("c")));
    }

    [Fact]
    public void Apply_ATypeTab_KeepsOnlyThatType()
    {
        Assert.Equal(["text"], NameList(ColorListQuery.Default.WithTab(ColorTabEnum.Text), Row("border", FilterColorTypeEnum.Border), Row("text")));
    }

    [Fact]
    public void Apply_Search_MatchesPartOfTheNameWhateverTheCase_AndIgnoresSpacesRoundIt()
    {
        Assert.Equal(["Dark Red"], NameList(ColorListQuery.Default.WithSearch("  red "), Row("Blue"), Row("Dark Red")));
    }

    [Fact]
    public void Apply_AColorWithNoName_IsSearchedAndSortedByTheWordShownForIt()
    {
        Assert.Equal([""], NameList(ColorListQuery.Default.WithSearch("unnamed"), Row("Blue"), Row("")));
        Assert.Equal(["Blue", "", "White"], NameList(ColorListQuery.Default.WithSortClicked(ColorSortEnum.Name), Row("White"), Row(""), Row("Blue")));
    }

    [Fact]
    public void WithSortClicked_GoesAscendingThenDescendingThenBackToTheLibraryOrder()
    {
        ColorListRow[] rowList = [Row("b"), Row("C"), Row("a")];
        ColorListQuery ascending = ColorListQuery.Default.WithSortClicked(ColorSortEnum.Name);
        ColorListQuery descending = ascending.WithSortClicked(ColorSortEnum.Name);

        Assert.Equal(["a", "b", "C"], NameList(ascending, rowList));
        Assert.Equal(["C", "b", "a"], NameList(descending, rowList));
        Assert.Equal(["b", "C", "a"], NameList(descending.WithSortClicked(ColorSortEnum.Name), rowList));
    }

    [Fact]
    public void Apply_ByUsage_SortsByTheCount_AndKeepsTheOrderOfEquals()
    {
        ColorListQuery query = ColorListQuery.Default.WithSortClicked(ColorSortEnum.Usage);

        Assert.Equal(["none", "one", "also one", "many"], NameList(query, Row("one", usage: 1), Row("many", usage: 99), Row("none"), Row("also one", usage: 1)));
    }

    [Fact]
    public void Apply_ByType_SortsInTheOrderOfTheTypes()
    {
        ColorListQuery query = ColorListQuery.Default.WithSortClicked(ColorSortEnum.Type);

        Assert.Equal(["text", "border", "background"], NameList(query, Row("background", FilterColorTypeEnum.Background), Row("border", FilterColorTypeEnum.Border), Row("text")));
    }

    [Fact]
    public void Apply_TabSearchAndSort_AllHold()
    {
        ColorListQuery query = ColorListQuery.Default.WithTab(ColorTabEnum.Border).WithSearch("red").WithSortClicked(ColorSortEnum.Name);

        Assert.Equal(["Red one", "Red two"], NameList(query, Row("Red two", FilterColorTypeEnum.Border), Row("Red text"), Row("Blue", FilterColorTypeEnum.Border), Row("Red one", FilterColorTypeEnum.Border)));
    }
}
