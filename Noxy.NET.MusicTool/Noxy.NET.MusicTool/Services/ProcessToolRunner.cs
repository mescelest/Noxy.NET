using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Noxy.NET.MusicTool.Interfaces;
using Noxy.NET.MusicTool.Models;

namespace Noxy.NET.MusicTool.Services;

public class ProcessToolRunner(string folderTools) : IToolRunner
{
    private const string FileTool = "program.exe";

    // Held as long as the app runs, and never closed by it: Windows does that when the app goes away.
    private readonly ProcessJob _job = new();

    public async Task<int> Run(IReadOnlyList<string> argumentList, Action<OutputLine> onLine, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();

        ProcessStartInfo info = new(Path.Combine(folderTools, FileTool))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (string argument in argumentList) info.ArgumentList.Add(argument);
        // The tool finds ffmpeg and ffprobe here, before any other copy on the machine.
        info.Environment["PATH"] = folderTools + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");

        using Process process = new();
        process.StartInfo = info;
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null) onLine(new(e.Data, false));
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null) onLine(new(e.Data, e.Data.StartsWith("ERROR:", StringComparison.Ordinal)));
        };

        try
        {
            process.Start();
            AddToJob(process);
        }
        catch (Win32Exception e)
        {
            onLine(new($"ERROR: Could not start {info.FileName}: {e.Message}", true));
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
            // The tool starts ffmpeg and deno, which would keep running and hold files open.
            process.Kill(true);
            await process.WaitForExitAsync(CancellationToken.None);
            throw;
        }

        return process.ExitCode;
    }

    private void AddToJob(Process process)
    {
        try
        {
            _job.Add(process);
        }
        catch (Win32Exception) when (process.HasExited)
        {
            // It ended before it could be added, so there is nothing left to end with the app.
        }
    }
}
