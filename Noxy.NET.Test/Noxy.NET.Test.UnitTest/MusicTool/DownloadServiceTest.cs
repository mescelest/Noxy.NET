using Noxy.NET.MusicTool.Models;
using Noxy.NET.MusicTool.Services;
using Noxy.NET.Test.MusicTool.Fakes;
using File = TagLib.File;

namespace Noxy.NET.Test.MusicTool;

public sealed class DownloadServiceTest : IDisposable
{
    private readonly TestFolder _save = new();
    private readonly List<OutputLine> _lineList = [];

    public void Dispose() => _save.Dispose();

    private async Task Run(FakeToolRunner runner, bool isPlaylist = false, string? folderSave = null)
    {
        DownloadService service = new(runner, @"C:\Tools");
        await service.Run(new("https://x.test", folderSave ?? _save.Path, isPlaylist, SongSelection.All), _lineList.Add, TestContext.Current.CancellationToken);
    }

    private string[] SavedList => [.. Directory.GetFiles(_save.Path).Select(path => Path.GetFileName(path)!).Order()];

    [Fact]
    public async Task Run_Single()
    {
        FakeToolRunner runner = new((folder, _) =>
        {
            FakeToolRunner.AddSong(folder, "a", "T");
            return 0;
        });

        await Run(runner);

        Assert.Equal(["T.mp3"], SavedList);
        using (File file = File.Create(Path.Combine(_save.Path, "T.mp3"))) Assert.Equal("T", file.Tag.Title);
        Assert.False(Directory.Exists(runner.FolderTemp));
        Assert.Equal([new("Saved T.mp3", false), new OutputLine("Done. Songs saved: 1", false)], _lineList);
    }

    [Fact]
    public async Task Run_SingleFails()
    {
        FakeToolRunner runner = new((folder, _) =>
        {
            FakeToolRunner.AddSong(folder, "a", "T");
            return 1;
        });

        await Run(runner);

        Assert.Empty(SavedList);
        Assert.Equal(new("Nothing was saved.", true), _lineList[^1]);
        Assert.False(Directory.Exists(runner.FolderTemp));
    }

    [Fact]
    public async Task Run_PlaylistOneFails()
    {
        FakeToolRunner runner = new((folder, onLine) =>
        {
            FakeToolRunner.AddSong(folder, "a", "A");
            FakeToolRunner.AddSong(folder, "b", "B", isFinished: false);
            onLine(new("ERROR: b is gone", true));
            return 1;
        });

        await Run(runner, true);

        Assert.Equal(["A.mp3"], SavedList);
        Assert.Equal([new("Done. Songs saved: 1", false), new OutputLine("ERROR: b is gone", true)], _lineList[^2..]);
    }

    [Fact]
    public async Task Run_BrokenJson()
    {
        FakeToolRunner runner = new((folder, _) =>
        {
            FakeToolRunner.AddSong(folder, "a", "A", json: "{");
            FakeToolRunner.AddSong(folder, "b", "B");
            return 0;
        });

        await Run(runner, true);

        Assert.Equal(["B.mp3"], SavedList);
        Assert.Contains(_lineList, line => line.IsError && line.Text.StartsWith("Could not save a:"));
    }

    [Fact]
    public async Task Run_SaveFolderMissing()
    {
        FakeToolRunner runner = new((_, _) => 0);
        string missing = Path.Combine(_save.Path, "nope");

        await Run(runner, folderSave: missing);

        Assert.Equal(0, runner.Calls);
        Assert.Equal([new OutputLine($"The save folder does not exist: {missing}", true)], _lineList);
    }

    [Fact]
    public async Task Run_Cancelled()
    {
        FakeToolRunner runner = new((folder, _) =>
        {
            FakeToolRunner.AddSong(folder, "a", "A");
            throw new OperationCanceledException();
        });

        await Run(runner);

        Assert.Empty(SavedList);
        Assert.False(Directory.Exists(runner.FolderTemp));
        Assert.Equal(new("Cancelled. Nothing was saved.", true), _lineList[^1]);
    }

    [Fact]
    public async Task UpdateTools_Runs()
    {
        FakeToolRunner runner = new((_, _) => 0);

        await new DownloadService(runner, @"C:\Tools").UpdateTools(_lineList.Add, TestContext.Current.CancellationToken);

        Assert.Equal(["-U"], runner.ArgumentList);
    }

    [Fact]
    public async Task Run_RemovesLeftoversOfAnEarlierStart()
    {
        string root = Path.Combine(Path.GetTempPath(), "MusicTool");
        string old = Path.Combine(root, "test-old-" + Guid.NewGuid().ToString("N"));
        string recent = Path.Combine(root, "test-recent-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(old);
        Directory.CreateDirectory(recent);
        Directory.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-2));

        try
        {
            await Run(new((_, _) => 0));

            Assert.False(Directory.Exists(old));
            Assert.True(Directory.Exists(recent));
        }
        finally
        {
            Directory.Delete(recent);
        }
    }
}
