using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Services;

// A program on this PC. Pattern of Noxy.NET.MusicTool's ProcessToolRunner.
public class LocalProcess : ILocalProcess
{
    public void Start(string file) => Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });

    public async Task<int> Run(string file, IReadOnlyList<string> argumentList, string? workingFolder, Action<LogLine> onLine, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        ProcessStartInfo info = new(file)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        if (workingFolder is not null) info.WorkingDirectory = workingFolder;
        foreach (string argument in argumentList) info.ArgumentList.Add(argument);

        using Process process = new();
        process.StartInfo = info;
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null) onLine(new(e.Data, LogLevelEnum.Info));
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null) onLine(new(e.Data, LogLevelEnum.Info));
        };

        try
        {
            process.Start();
        }
        catch (Win32Exception e)
        {
            onLine(new($"Could not start {file}: {e.Message}", LogLevelEnum.Error));
            return -1;
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(true);
            throw;
        }

        // The last lines of the output may still be on their way when the process is gone.
        process.WaitForExit();
        return process.ExitCode;
    }
}
