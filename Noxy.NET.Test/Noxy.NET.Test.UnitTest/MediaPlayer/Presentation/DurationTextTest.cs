using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class DurationTextTest
{
    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(7, "0:07")]
    [InlineData(185, "3:05")]
    [InlineData(3599, "59:59")]
    [InlineData(3723, "1:02:03")]
    [InlineData(90000, "25:00:00")]
    public void ToDurationText_FormatsMinutesAndSeconds_OrHoursFromOneHour(int seconds, string expected)
    {
        TimeSpan? duration = TimeSpan.FromSeconds(seconds);

        Assert.Equal(expected, duration.ToDurationText());
    }

    [Fact]
    public void ToDurationText_OfNoDuration_IsEmpty()
    {
        TimeSpan? duration = null;

        Assert.Equal(string.Empty, duration.ToDurationText());
    }
}
