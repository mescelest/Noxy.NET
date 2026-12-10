using Noxy.NET.MusicTool.Models;

namespace Noxy.NET.MusicTool.Interfaces;

public interface IToolRunner
{
    // Runs the tool to its end and gives its exit code. Throws OperationCanceledException when cancelled.
    Task<int> Run(IReadOnlyList<string> argumentList, Action<OutputLine> onLine, CancellationToken token);
}
