using Noxy.NET.MusicTool.Interfaces;
using Noxy.NET.MusicTool.Models;
using Noxy.NET.MusicTool.Services;

namespace Noxy.NET.Test.MusicTool.Fakes;

// Stands in for the tool: it puts files in the temporary folder as the tool would.
public class FakeToolRunner(Func<string, Action<OutputLine>, int> act) : IToolRunner
{
    public int Calls { get; private set; }

    public string? FolderTemp { get; private set; }

    public IReadOnlyList<string>? ArgumentList { get; private set; }

    public Task<int> Run(IReadOnlyList<string> argumentList, Action<OutputLine> onLine, CancellationToken token)
    {
        Calls++;
        ArgumentList = argumentList;
        int output = argumentList.ToList().IndexOf("-o");
        if (output >= 0) FolderTemp = argumentList[output + 1][..argumentList[output + 1].LastIndexOf('\\')];

        return Task.FromResult(act(FolderTemp ?? "", onLine));
    }

    public static void AddSong(string folder, string id, string title, bool isFinished = true, string? json = null)
    {
        File.WriteAllBytes(Path.Combine(folder, id + ".mp3"), TestFolder.Mp3Bytes());
        File.WriteAllText(Path.Combine(folder, id + ".info.json"), json ?? $$"""{"id":"{{id}}","title":"{{title}}"}""");
        if (isFinished) File.AppendAllText(Path.Combine(folder, DownloadArguments.FileFinished), id + "\n");
    }
}
