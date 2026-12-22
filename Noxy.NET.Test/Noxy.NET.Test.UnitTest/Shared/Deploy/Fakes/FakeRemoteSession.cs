using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Test.Shared.Deploy.Fakes;

// Records what a step asks of the server, in order. A command gets the exit code of the first script that is a prefix of it, and the output lines of the same script.
public class FakeRemoteSession : IRemoteSession
{
    public FakeRemoteSession(List<string>? journal = null) => Calls = journal ?? [];

    public List<string> Calls { get; }
    public Dictionary<string, int> ExitCodeByPrefix { get; } = [];
    public Dictionary<string, string[]> OutputByPrefix { get; } = [];

    // What an uploaded file held at the moment it was uploaded, by remote path: the local file may be gone afterwards.
    public Dictionary<string, string> UploadedTextByRemote { get; } = [];

    // Awaited before the command answers: a test can make it wait for a cancel, as a live log does.
    public Func<string, CancellationToken, Task>? OnRun { get; set; }

    public async Task<int> Run(string command, Action<LogLine> onLine, CancellationToken token)
    {
        Calls.Add("run: " + command);
        if (OnRun is not null) await OnRun(command, token);
        foreach ((string prefix, string[] lineList) in OutputByPrefix)
        {
            if (!command.StartsWith(prefix, StringComparison.Ordinal)) continue;
            foreach (string line in lineList) onLine(new(line, LogLevelEnum.Info));
        }

        foreach ((string prefix, int code) in ExitCodeByPrefix)
        {
            if (command.StartsWith(prefix, StringComparison.Ordinal)) return code;
        }

        return 0;
    }

    public Task UploadFolder(string localFolder, string remoteFolder, Action<string> say, CancellationToken token)
    {
        Calls.Add($"upload folder: {localFolder} -> {remoteFolder}");
        return Task.CompletedTask;
    }

    public Task UploadFile(string localFile, string remoteFile, Action<string> say, CancellationToken token)
    {
        Calls.Add($"upload file: {localFile} -> {remoteFile}");
        if (File.Exists(localFile)) UploadedTextByRemote[remoteFile] = File.ReadAllText(localFile);
        return Task.CompletedTask;
    }

    public Task DownloadMatching(string remoteFolder, string namePrefix, string localFolder, CancellationToken token)
    {
        Calls.Add($"download: {remoteFolder}/{namePrefix}* -> {localFolder}");
        return Task.CompletedTask;
    }
}
