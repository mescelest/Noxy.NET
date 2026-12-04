using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class RegistrationModeChoiceTest
{
    [Fact]
    public void ListAll_HasThreeModes_InTheOrderClosedInviteOnlyOpen()
    {
        List<(RegistrationModeEnum Mode, string Title, string Description)> list = RegistrationModeChoice.ListAll();

        Assert.Equal([RegistrationModeEnum.Closed, RegistrationModeEnum.InviteOnly, RegistrationModeEnum.Open], list.Select(x => x.Mode));
    }

    [Fact]
    public void ListAll_GivesEveryModeItsOwnWords()
    {
        List<(RegistrationModeEnum Mode, string Title, string Description)> list = RegistrationModeChoice.ListAll();

        Assert.All(list, x => Assert.False(string.IsNullOrWhiteSpace(x.Title) || string.IsNullOrWhiteSpace(x.Description)));
        Assert.Equal(3, list.Select(x => x.Title).Distinct().Count());
        Assert.Equal(Enum.GetValues<RegistrationModeEnum>().Length, list.Count);
    }
}
