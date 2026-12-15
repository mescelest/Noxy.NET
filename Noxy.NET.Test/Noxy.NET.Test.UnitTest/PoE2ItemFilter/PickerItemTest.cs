using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What the picker shows of the groups and blocks of the library when something is added to a filter or a group.
public class PickerItemTest
{
    private static readonly FilterBlock Plain = new() { Name = "Plain" };
    private static readonly FilterBlock Subscribed = new() { Name = "Subscribed", Origin = new() { OnlineID = Guid.NewGuid(), Version = 2 } };
    private static readonly LibraryGroup Currency = new() { Name = "Currency", BlockIDList = [Plain.ID, Subscribed.ID] };
    private static readonly LibraryGroup Empty = new() { Name = string.Empty, Origin = new() { OnlineID = Guid.NewGuid(), Version = 1 } };

    [Fact]
    public void OfGroups_KeepsTheOrderOfTheLibrary_AndNamesAndCountsEachGroup()
    {
        IReadOnlyList<PickerItem> list = PickerItem.OfGroups([Currency, Empty], []);

        Assert.Equal([Currency.ID, Empty.ID], list.Select(x => x.ID));
        Assert.Equal("Currency", list[0].Name);
        Assert.Equal("2 blocks", list[0].Summary);
        Assert.Equal("Unnamed group", list[1].Name);
        Assert.Equal("0 blocks", list[1].Summary);
    }

    [Fact]
    public void OfGroups_MarksWhatIsSubscribed_AndWhatIsAlreadyThere()
    {
        IReadOnlyList<PickerItem> list = PickerItem.OfGroups([Currency, Empty], [Currency.ID]);

        Assert.False(list[0].IsSubscribed);
        Assert.True(list[0].IsDisabled);
        Assert.True(list[1].IsSubscribed);
        Assert.False(list[1].IsDisabled);
    }

    [Fact]
    public void OfBlocks_NamesAndSummarisesEachBlock_AndMarksTheSubscribedAndTheOnesAlreadyThere()
    {
        IReadOnlyList<PickerItem> list = PickerItem.OfBlocks([Plain, Subscribed], [Subscribed.ID]);

        Assert.Equal(["Plain", "Subscribed"], list.Select(x => x.Name));
        Assert.Equal($"{CountTextOf(Plain.RuleCount, "rule")} · {CountTextOf(Plain.BaseTypeCount, "base type")}", list[0].Summary);
        Assert.False(list[0].IsSubscribed);
        Assert.True(list[1].IsSubscribed);
        Assert.False(list[0].IsDisabled);
        Assert.True(list[1].IsDisabled);
    }

    [Fact]
    public void Filter_KeepsWhatTheNameHas_AndTheOrder()
    {
        IReadOnlyList<PickerItem> list = PickerItem.OfGroups([Currency, Empty, new() { Name = "Rings of power" }], []);

        Assert.Equal(["Currency"], new NameSearch("curr").Apply(list, x => x.Name).Select(x => x.Name));
        Assert.Equal(3, new NameSearch(" ").Apply(list, x => x.Name).Count());
    }

    private static string CountTextOf(int count, string singular) => CountText.Of(count, singular);
}
