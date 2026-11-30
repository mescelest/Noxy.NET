using Noxy.NET.MediaPlayer.Application.Models.Upload;

namespace Noxy.NET.Test.MediaPlayer.Services;

public class LoudnessReportTest
{
    private const string Summary = """
                                   [Parsed_ebur128_0 @ 000001] Summary:

                                     Integrated loudness:
                                       I:         {0} LUFS
                                       Threshold: -24.3 LUFS

                                     Loudness range:
                                       LRA:         5.1 LU
                                   """;

    [Fact]
    public void Parse_ReadsTheIntegratedLoudnessOfTheSummary()
    {
        double? loudness = LoudnessReport.Parse(string.Format(Summary, "-14.2"));

        Assert.Equal(-14.2, loudness!.Value, 0.0001);
    }

    [Fact]
    public void Parse_UsesTheSummary_NotTheRunningValuesBeforeIt()
    {
        string text = "[Parsed_ebur128_0 @ 1] t: 0.1  M: -20.0 S: -22.0     I: -99.0 LUFS     LRA: 0.0 LU\n" + string.Format(Summary, "-9.5");

        Assert.Equal(-9.5, LoudnessReport.Parse(text)!.Value, 0.0001);
    }

    [Fact]
    public void Parse_ASilentFile_IsNull()
    {
        Assert.Null(LoudnessReport.Parse(string.Format(Summary, "-inf")));
    }

    [Fact]
    public void Parse_AValueAtOrBelowTheMeasurementFloor_IsNull()
    {
        Assert.Null(LoudnessReport.Parse(string.Format(Summary, "-70.0")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Error opening input file")]
    public void Parse_TextWithoutASummary_IsNull(string text)
    {
        Assert.Null(LoudnessReport.Parse(text));
    }
}
