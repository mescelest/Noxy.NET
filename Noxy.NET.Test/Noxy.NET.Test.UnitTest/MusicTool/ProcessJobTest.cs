using System.Diagnostics;
using Noxy.NET.MusicTool.Services;

namespace Noxy.NET.Test.MusicTool;

public class ProcessJobTest
{
    // Closing the job is what Windows does when the app goes away, however it goes away.
    [Fact]
    public async Task Dispose_EndsTheProcesses()
    {
        using Process process = Process.Start(new ProcessStartInfo("ping", "-n 60 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false })!;
        try
        {
            ProcessJob job = new();
            job.Add(process);

            job.Dispose();

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(10));
            await process.WaitForExitAsync(timeout.Token);
            Assert.True(process.HasExited);
        }
        finally
        {
            if (!process.HasExited) process.Kill(true);
        }
    }
}
