using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class CrossfadeCurveTest
{
    private const double Tolerance = 0.0001;

    [Fact]
    public void TheEnds_AreFullAndSilent()
    {
        Assert.Equal(1, CrossfadeCurve.OutVolume(0), Tolerance);
        Assert.Equal(0, CrossfadeCurve.OutVolume(1), Tolerance);
        Assert.Equal(0, CrossfadeCurve.InVolume(0), Tolerance);
        Assert.Equal(1, CrossfadeCurve.InVolume(1), Tolerance);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.25)]
    [InlineData(0.5)]
    [InlineData(0.9)]
    public void TheTwoVolumes_KeepTheSamePowerThroughTheFade(double progress)
    {
        double power = Math.Pow(CrossfadeCurve.OutVolume(progress), 2) + Math.Pow(CrossfadeCurve.InVolume(progress), 2);

        Assert.Equal(1, power, Tolerance);
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(1.5)]
    public void AProgressOutsideZeroToOne_IsClamped(double progress)
    {
        Assert.Equal(CrossfadeCurve.OutVolume(Math.Clamp(progress, 0, 1)), CrossfadeCurve.OutVolume(progress), Tolerance);
        Assert.Equal(CrossfadeCurve.InVolume(Math.Clamp(progress, 0, 1)), CrossfadeCurve.InVolume(progress), Tolerance);
    }
}
