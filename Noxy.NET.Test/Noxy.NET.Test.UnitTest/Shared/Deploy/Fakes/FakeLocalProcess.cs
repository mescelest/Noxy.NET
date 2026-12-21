using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Test.Shared.Deploy.Fakes;

// Records the programs a step starts. A call gets the exit code of the first script whose text the file and arguments, joined by spaces, start with.
public class FakeLocalProcess : ILocalProcess
{
    public FakeLocalProcess(List<string>? journal = null) => Calls = journal ?? [];

    public List<string> Calls { get; }
    public List<IReadOnlyList<string>> ArgumentLists { get; } = [];
    public Dictionary<string, int> ExitCodeByPrefix { get; } = [];
    public Dictionary<string, string[]> OutputByPrefix { get; } = [];

    // Run when the program is "started", so a test can create the files a real run would have made.
    public Action<string, IReadOnlyList<string>>? OnRun { get; set; }

    public void Start(string file) => Calls.Add("start: " + file);

    public Task<int> Run(string file, IReadOnlyList<string> argumentList, string? workingFolder, Action<LogLine> onLine, CancellationToken token)
    {
        string text = file + " " + string.Join(" ", argumentList);
        Calls.Add("local: " + text);
        ArgumentLists.Add(argumentList);
        OnRun?.Invoke(file, argumentList);
        foreach ((string prefix, string[] lineList) in OutputByPrefix)
        {
            if (!text.StartsWith(prefix, StringComparison.Ordinal)) continue;
            foreach (string line in lineList) onLine(new(line, LogLevelEnum.Info));
        }

        foreach ((string prefix, int code) in ExitCodeByPrefix)
        {
            if (text.StartsWith(prefix, StringComparison.Ordinal)) return Task.FromResult(code);
        }

        return Task.FromResult(0);
    }
}
