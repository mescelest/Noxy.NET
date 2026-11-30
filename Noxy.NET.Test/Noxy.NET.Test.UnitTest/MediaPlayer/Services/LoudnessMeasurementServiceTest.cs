using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Services;

namespace Noxy.NET.Test.MediaPlayer.Services;

public class LoudnessMeasurementServiceTest
{
    private static LoudnessMeasurementService Create(string ffmpegPath = "ffmpeg", int timeoutSeconds = 30)
    {
        return new(Options.Create(new ConfigLoudness { FfmpegPath = ffmpegPath, TimeoutSeconds = timeoutSeconds }), NullLogger<LoudnessMeasurementService>.Instance);
    }

    private static bool FfmpegIsInstalled()
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo("ffmpeg", "-version") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
            process?.WaitForExit();

            return process?.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    [Fact]
    public async Task Measure_AProgramThatDoesNotExist_ReturnsNull()
    {
        double? loudness = await Create("ffmpeg-that-is-not-installed").Measure("any.mp3", TestContext.Current.CancellationToken);

        Assert.Null(loudness);
    }

    [Fact]
    public async Task Measure_ASineWave_ReturnsALoudness_WhenFfmpegIsInstalled()
    {
        Assert.SkipUnless(FfmpegIsInstalled(), "ffmpeg is not installed.");
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");
        try
        {
            using (Process generate = Process.Start(new ProcessStartInfo("ffmpeg", $"-nostats -hide_banner -f lavfi -i sine=frequency=440:duration=1 \"{path}\"") { RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true })!)
            {
                await generate.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
                await generate.WaitForExitAsync(TestContext.Current.CancellationToken);
            }

            double? loudness = await Create().Measure(path, TestContext.Current.CancellationToken);

            Assert.NotNull(loudness);
            Assert.InRange(loudness.Value, -40, 0);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
