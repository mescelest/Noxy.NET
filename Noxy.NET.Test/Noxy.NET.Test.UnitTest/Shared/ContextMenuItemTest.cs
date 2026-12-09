using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Test.Shared;

public class ContextMenuItemTest
{
    [Fact]
    public void AnItemWithoutAChoice_IsNotACheckbox()
    {
        Assert.Null(ContextMenuItem.Item("Open").IsChecked);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACheckboxItem_KnowsWhetherItIsTicked_AndCanBeChosen(bool isChecked)
    {
        ContextMenuItem item = ContextMenuItem.Item("Genre", closesMenu: false, isChecked: isChecked);

        Assert.Equal(isChecked, item.IsChecked);
        Assert.True(item.IsEnabled);
        Assert.False(item.ClosesMenu);
    }
}
