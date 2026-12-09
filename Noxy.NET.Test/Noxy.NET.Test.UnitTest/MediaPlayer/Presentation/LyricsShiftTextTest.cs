using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class LyricsShiftTextTest
{
    [Theory]
    [InlineData("1.5", 1500)]
    [InlineData("-2", -2000)]
    [InlineData("+0,25", 250)]
    [InlineData("  3 ", 3000)]
    public void TryGetDelta_ReadsSignedSeconds(string text, int expectedMilliseconds)
    {
        bool isValid = new LyricsShiftText(text).TryGetDelta(out TimeSpan delta);

        Assert.True(isValid);
        Assert.Equal(TimeSpan.FromMilliseconds(expectedMilliseconds), delta);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1e999")]
    [InlineData("6001")]
    [InlineData("-6001")]
    [InlineData("NaN")]
    public void TryGetDelta_RefusesWhatIsNoMoveOrTooFar(string text)
    {
        Assert.False(new LyricsShiftText(text).TryGetDelta(out TimeSpan delta));
        Assert.Equal(TimeSpan.Zero, delta);
    }
}
