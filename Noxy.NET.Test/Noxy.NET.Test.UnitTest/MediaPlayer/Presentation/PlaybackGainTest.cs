using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class PlaybackGainTest
{
    private const double Tolerance = 0.001;

    [Fact]
    public void Apply_AQuieterFileThanTheTarget_IsBoostedByTheDifference()
    {
        // -24 against a target of -18 is +6 dB, a factor of about 1.995.
        Assert.Equal(0.4988, PlaybackGain.From(-24, -18).Apply(0.25), Tolerance);
    }

    [Fact]
    public void Apply_ALouderFileThanTheTarget_IsTurnedDown()
    {
        // -10 against -18 is -8 dB, a factor of about 0.398.
        Assert.Equal(0.398, PlaybackGain.From(-10, -18).Apply(1), Tolerance);
    }

    [Fact]
    public void Apply_ABoostPastFullVolume_IsClampedToFullVolume()
    {
        Assert.Equal(1.0, PlaybackGain.From(-30, -18).Apply(0.9), Tolerance);
    }

    [Fact]
    public void Apply_NoLoudness_LeavesTheVolumeAlone()
    {
        Assert.Equal(0.37, PlaybackGain.From(null, -18).Apply(0.37), Tolerance);
        Assert.Equal(0.37, PlaybackGain.None.Apply(0.37), Tolerance);
    }

    [Fact]
    public void Apply_ASilentVolume_StaysSilent()
    {
        Assert.Equal(0, PlaybackGain.From(-30, -18).Apply(0), Tolerance);
    }

    [Fact]
    public void Apply_AFileAtTheTarget_LeavesTheVolumeAlone()
    {
        Assert.Equal(0.6, PlaybackGain.From(-18, -18).Apply(0.6), Tolerance);
    }
}
