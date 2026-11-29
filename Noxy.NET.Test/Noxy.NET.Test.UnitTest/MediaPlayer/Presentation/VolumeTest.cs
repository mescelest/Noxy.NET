using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class VolumeTest
{
    [Fact]
    public void Of_RemembersTheLevel_WhileItIsAboveZero()
    {
        Assert.Equal(70, Volume.Of(70, 20, 50).RememberedPercent);
    }

    [Fact]
    public void Of_AtZero_KeepsTheLevelBefore()
    {
        Assert.Equal(30, Volume.Of(0, 30, 50).RememberedPercent);
    }

    [Fact]
    public void Of_AtZero_WithNothingRemembered_RemembersTheUnmuteLevel()
    {
        Assert.Equal(80, Volume.Of(0, 0, 80).RememberedPercent);
    }

    [Fact]
    public void Of_ClampsEveryLevelToItsRange()
    {
        Volume high = Volume.Of(150, -5, 300);
        Assert.Equal(100, high.Percent);
        Assert.Equal(100, high.UnmutePercent);

        Volume low = Volume.Of(-3, 150, 0);
        Assert.Equal(0, low.Percent);
        Assert.Equal(100, low.RememberedPercent);
        Assert.Equal(1, low.UnmutePercent);
    }

    [Fact]
    public void Toggle_WhenNotMuted_MutesAndRemembersTheLevel()
    {
        Volume muted = Volume.Of(70, 50, 50).Toggle();

        Assert.Equal(0, muted.Percent);
        Assert.Equal(70, muted.RememberedPercent);
        Assert.True(muted.IsMuted);
    }

    [Fact]
    public void Toggle_WhenMuted_PutsTheRememberedLevelBack()
    {
        Volume unmuted = Volume.Of(0, 70, 50).Toggle();

        Assert.Equal(70, unmuted.Percent);
        Assert.False(unmuted.IsMuted);
    }

    [Fact]
    public void Toggle_Twice_ReturnsToTheStart()
    {
        Volume start = Volume.Of(40, 40, 50);

        Assert.Equal(start, start.Toggle().Toggle());
    }

    [Fact]
    public void Toggle_WhenMutedWithNothingRemembered_GivesTheUnmuteLevel()
    {
        Assert.Equal(65, Volume.Of(0, 0, 65).Toggle().Percent);
    }

    [Fact]
    public void WithPercent_ToZero_IsMuted_AndKeepsTheLevelBefore()
    {
        Volume muted = Volume.Of(60, 60, 50).WithPercent(0);

        Assert.True(muted.IsMuted);
        Assert.Equal(60, muted.RememberedPercent);
    }

    [Fact]
    public void WithPercent_UpFromZero_IsUnmuting()
    {
        Volume unmuted = Volume.Of(0, 60, 50).WithPercent(35);

        Assert.Equal(35, unmuted.Percent);
        Assert.Equal(35, unmuted.RememberedPercent);
        Assert.False(unmuted.IsMuted);
    }

    [Fact]
    public void ALevelChangedWhileMuted_IsRemembered()
    {
        Volume muted = Volume.Of(0, 60, 50).WithPercent(25).Toggle();

        Assert.True(muted.IsMuted);
        Assert.Equal(25, muted.RememberedPercent);
    }

    [Fact]
    public void WithPercent_KeepsTheUnmuteLevel()
    {
        Assert.Equal(80, Volume.Of(10, 10, 80).WithPercent(20).UnmutePercent);
    }
}
