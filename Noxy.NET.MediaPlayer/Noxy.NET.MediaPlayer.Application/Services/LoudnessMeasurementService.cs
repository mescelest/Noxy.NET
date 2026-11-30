using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Upload;

namespace Noxy.NET.MediaPlayer.Application.Services;

public class LoudnessMeasurementService(IOptions<ConfigLoudness> config, ILogger<LoudnessMeasurementService> logger) : ILoudnessMeasurementService
{
    public async Task<double?> Measure(string path, CancellationToken cancellationToken)
    {
        ProcessStartInfo info = new()
        {
            FileName = config.Value.FfmpegPath,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        // The path is one argument of its own, never part of a command line that a shell would split.
        foreach (string argument in new[] { "-nostats", "-hide_banner", "-i", path, "-af", "ebur128=peak=none", "-f", "null", "-" }) info.ArgumentList.Add(argument);

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(config.Value.TimeoutSeconds));

        Process? process = null;
        try
        {
            process = Process.Start(info);
            if (process is null) return null;

            Task<string> errorTask = process.StandardError.ReadToEndAsync(timeout.Token);
            _ = process.StandardOutput.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);

            return process.ExitCode == 0 ? LoudnessReport.Parse(await errorTask) : null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Only the time limit ran out, not the caller's cancellation.
            logger.LogWarning("Measuring the loudness took longer than {Seconds} seconds.", config.Value.TimeoutSeconds);

            return null;
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or InvalidOperationException)
        {
            // The type only: the message may carry a path.
            logger.LogWarning("The loudness could not be measured ({ExceptionType}).", exception.GetType().Name);

            return null;
        }
        finally
        {
            if (process is not null)
            {
                if (!process.HasExited) process.Kill(true);
                process.Dispose();
            }
        }
    }
}
