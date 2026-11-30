using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsTimeTest
{
    [Theory]
    [InlineData(0.0, "00:00.00")]
    [InlineData(1.5, "00:01.50")]
    [InlineData(65.0, "01:05.00")]
    [InlineData(3599.99, "59:59.99")]
    [InlineData(5999.99, "99:59.99")]
    [InlineData(99999.0, "99:59.99")]
    [InlineData(-4.0, "00:00.00")]
    [InlineData(1.234, "00:01.23")]
    public void Format_IsMmSsXx_HeldBetweenZeroAndTheMaximum(double seconds, string expected)
    {
        Assert.Equal(expected, LyricsTime.Format(TimeSpan.FromSeconds(seconds)));
    }

    [Theory]
    [InlineData("1:05", 65.0)]
    [InlineData("01:05", 65.0)]
    [InlineData("01:05.5", 65.5)]
    [InlineData("01:05.50", 65.5)]
    [InlineData("01:05.123", 65.12)]
    [InlineData("01:05.126", 65.13)]
    [InlineData("0:00.01", 0.01)]
    [InlineData("99:59.99", 5999.99)]
    [InlineData("12.5", 12.5)]
    [InlineData("5", 5.0)]
    [InlineData("  01:05.50  ", 65.5)]
    [InlineData("01:05,5", 65.5)]
    public void TryParse_AcceptsTheUsualForms(string text, double seconds)
    {
        Assert.True(LyricsTime.TryParse(text, out TimeSpan time));
        Assert.Equal(seconds, time.TotalSeconds, 0.0001);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("-1:05")]
    [InlineData("100:00")]
    [InlineData("1:60")]
    [InlineData("1:5x")]
    [InlineData("1:05.")]
    [InlineData("1:05.1234")]
    [InlineData("1::05")]
    [InlineData("０１:０５")]
    [InlineData("١:٠٥")]
    public void TryParse_RefusesEverythingElse(string? text)
    {
        Assert.False(LyricsTime.TryParse(text, out TimeSpan time));
        Assert.Equal(TimeSpan.Zero, time);
    }

    [Fact]
    public void Step_FromNoTime_StartsAtZero()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), LyricsTime.Step(null, TimeSpan.FromSeconds(1)));
        Assert.Equal(TimeSpan.Zero, LyricsTime.Step(null, TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void Step_AddsTheDelta_AndHoldsTheTimeBetweenZeroAndTheMaximum()
    {
        Assert.Equal(TimeSpan.FromSeconds(11.5), LyricsTime.Step(TimeSpan.FromSeconds(10.5), TimeSpan.FromSeconds(1)));
        Assert.Equal(TimeSpan.Zero, LyricsTime.Step(TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(-1)));
        Assert.Equal(TimeSpan.FromSeconds(5999.99), LyricsTime.Step(TimeSpan.FromSeconds(5999.5), TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void Step_RoundsToHundredths()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(1230), LyricsTime.Step(TimeSpan.FromMilliseconds(1000), TimeSpan.FromMilliseconds(234)));
    }

    [Theory]
    [InlineData(1234, 1230)]
    [InlineData(1235, 1240)]
    [InlineData(0, 0)]
    [InlineData(-30, 0)]
    public void Round_IsToHundredths_NeverBelowZero(double milliseconds, double expected)
    {
        Assert.Equal(TimeSpan.FromMilliseconds(expected), LyricsTime.Round(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void FormatThenParse_GivesTheSameTime()
    {
        TimeSpan time = TimeSpan.FromSeconds(754.32);

        Assert.True(LyricsTime.TryParse(LyricsTime.Format(time), out TimeSpan parsed));
        Assert.Equal(time, parsed);
    }
}
