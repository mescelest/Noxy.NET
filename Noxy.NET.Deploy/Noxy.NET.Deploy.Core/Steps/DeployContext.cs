using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Steps;

// What a step works with. Log is the only way a step writes to the log.
public record DeployContext(IRemoteSession Remote, ILocalProcess Local, DeploySettings Settings, string Scratch, Action<LogLine> Log)
{
    // The application this run is for; the MediaPlayer unless the caller says otherwise.
    public DeployApp App { get; init; } = DeployApp.MediaPlayer;

    public ServerSettings Server => Settings.ServerFor(App);
    public RepoPaths Paths => new(Settings.RepoFolder, App);

    public void Say(string text, LogLevelEnum level = LogLevelEnum.Step) => Log(new(text, level));

    // Runs the command on the server; a non-zero exit code is a failure of the step.
    public async Task RunRemote(string command, CancellationToken token)
    {
        int code = await Remote.Run(command, Log, token);
        if (code != 0) throw new DeployStepException($"'{command}' failed on the server (exit code {code}).");
    }

    // Asks the server a yes/no question: true when the command exits with 0.
    public async Task<bool> TestRemote(string command, CancellationToken token) => await Remote.Run(command, _ => { }, token) == 0;

    // Runs a program and gives what it printed (without the lines it wrote as errors), for a value the tool needs, like a project property.
    public async Task<string> ReadLocal(string description, string file, IReadOnlyList<string> argumentList, CancellationToken token)
    {
        List<string> lineList = [];
        int code = await Local.Run(file, argumentList, null, line =>
        {
            if (line.Level != LogLevelEnum.Error) lineList.Add(line.Text);
        }, token);
        if (code != 0) throw new DeployStepException($"{description} failed (exit code {code}).");

        return string.Join("\n", lineList).Trim();
    }

    public async Task RunLocal(string description, string file, IReadOnlyList<string> argumentList, string? workingFolder, CancellationToken token)
    {
        int code = await Local.Run(file, argumentList, workingFolder, Log, token);
        if (code != 0) throw new DeployStepException($"{description} failed (exit code {code}).");
    }
}
