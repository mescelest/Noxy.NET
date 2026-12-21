using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Interfaces;

// A program on this PC, without a shell: the arguments are a list, so a path with a space or a # stays one argument.
public interface ILocalProcess
{
    // Runs to the end and gives the exit code (-1 when the program could not be started), with the output lines streamed to onLine.
    Task<int> Run(string file, IReadOnlyList<string> argumentList, string? workingFolder, Action<LogLine> onLine, CancellationToken token);

    // Opens the file as the user would by double-clicking it, and does not wait for it (an installer the user clicks through).
    void Start(string file);
}
