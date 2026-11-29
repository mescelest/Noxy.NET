using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class TimerDisplayTest
{
    private static TimeSpan Seconds(double value) => TimeSpan.FromSeconds(value);

    [Fact]
    public void Wide_ShowingPlayed()
    {
        TimerDisplay display = TimerDisplay.Of(Seconds(10), Seconds(180), showRemaining: false, isCompact: false);

        Assert.Equal("0:10 / 3:00", display.Text);
        Assert.True(display.CanToggle);
        Assert.False(display.ShowsRemaining);
    }

    [Fact]
    public void Wide_ShowingLeft()
    {
        TimerDisplay display = TimerDisplay.Of(Seconds(10), Seconds(180), showRemaining: true, isCompact: false);

        Assert.Equal("-2:50 / 3:00", display.Text);
        Assert.True(display.CanToggle);
        Assert.True(display.ShowsRemaining);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Compact_IsTheTimeLeftOnly_WhateverTheChoice(bool showRemaining)
    {
        TimerDisplay display = TimerDisplay.Of(Seconds(10), Seconds(180), showRemaining, isCompact: true);

        Assert.Equal("-2:50", display.Text);
        Assert.False(display.CanToggle);
        Assert.True(display.ShowsRemaining);
    }

    [Fact]
    public void AtTheStart_TheTimeLeftIsTheTotal()
    {
        Assert.Equal("-3:00 / 3:00", TimerDisplay.Of(Seconds(0), Seconds(180), showRemaining: true, isCompact: false).Text);
    }

    [Fact]
    public void AFractionalPosition_PlayedIsCut_LeftIsRoundedUp()
    {
        Assert.Equal("0:10 / 3:00", TimerDisplay.Of(Seconds(10.4), Seconds(180), showRemaining: false, isCompact: false).Text);
        Assert.Equal("-2:50 / 3:00", TimerDisplay.Of(Seconds(10.4), Seconds(180), showRemaining: true, isCompact: false).Text);
    }

    [Fact]
    public void PastTheEnd_TheTimeLeftIsZero_NotNegative()
    {
        Assert.Equal("-0:00 / 3:00", TimerDisplay.Of(Seconds(181), Seconds(180), showRemaining: true, isCompact: false).Text);
        Assert.Equal("-0:00", TimerDisplay.Of(Seconds(181), Seconds(180), showRemaining: true, isCompact: true).Text);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void UnknownDuration_ShowsThePlayedTimeOnly(bool showRemaining, bool isCompact)
    {
        TimerDisplay display = TimerDisplay.Of(Seconds(10), TimeSpan.Zero, showRemaining, isCompact);

        Assert.Equal("0:10", display.Text);
        Assert.False(display.CanToggle);
        Assert.False(display.ShowsRemaining);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void NoDurationAndNoPositionYet_ShowsAPlaceholder_AndCannotBePressed(bool showRemaining, bool isCompact)
    {
        TimerDisplay display = TimerDisplay.Of(TimeSpan.Zero, TimeSpan.Zero, showRemaining, isCompact);

        Assert.Equal("--:--", display.Text);
        Assert.False(display.CanToggle);
        Assert.False(display.ShowsRemaining);
    }

    [Fact]
    public void NoDuration_AndAPositionUnderASecond_IsStillThePlaceholder()
    {
        Assert.Equal("--:--", TimerDisplay.Of(Seconds(0.4), TimeSpan.Zero, showRemaining: false, isCompact: false).Text);
    }

    [Fact]
    public void AnHourOrMore_TheMinutesAreNotWrapped()
    {
        Assert.Equal("0:00 / 62:05", TimerDisplay.Of(Seconds(0), Seconds(3725), showRemaining: false, isCompact: false).Text);
    }
}
