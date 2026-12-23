using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class ServerUpdatePlanTest : IDisposable
{
    private const string Repo = @"D:\C# Projects\Noxy.NET";

    private readonly List<string> _journal = [];
    private readonly FakeRemoteSession _remote;
    private readonly FakeLocalProcess _local;
    private readonly string _scratch = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));
    private readonly List<LogLine> _logged = [];

    public ServerUpdatePlanTest()
    {
        _remote = new(_journal);
        _local = new(_journal);
    }

    public void Dispose()
    {
        if (Directory.Exists(_scratch)) Directory.Delete(_scratch, true);
    }

    private async Task<RunReport> Run(DeployPlan plan)
    {
        DeploySettings settings = DeploySettings.Default.WithServer(DeployApp.MediaPlayer, new("10.0.0.2", "pi", "linux-arm64", 900, "", "mediaplayer", 5000)) with { RepoFolder = Repo };
        DeployContext context = new(_remote, _local, settings, _scratch, _logged.Add);
        return await new DeployRun(new()).Run(plan, context, _ => { }, CancellationToken.None);
    }

    // Every marker must appear in the journal, in this order (each one after the one before).
    private void AssertOrder(params string[] markerList)
    {
        int from = 0;
        foreach (string marker in markerList)
        {
            int at = _journal.FindIndex(from, entry => entry.Contains(marker, StringComparison.Ordinal));
            Assert.True(at >= 0, $"'{marker}' not found after position {from} in:\n{string.Join("\n", _journal)}");
            from = at + 1;
        }
    }

    [Fact]
    public async Task Update_RunsTheScriptOrder()
    {
        RunReport report = await Run(ServerUpdatePlan.Build(true, true));

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        AssertOrder("sudo systemctl stop mediaplayer", "dotnet publish", "upload folder", "chmod +x '/opt/mediaplayer/Noxy.NET.MediaPlayer.API'",
            "test -f", "cp ", "download:", "dotnet ef", "upload file", "rm -f", "sudo systemctl restart mediaplayer");
    }

    [Fact]
    public async Task Database_BackupComesBeforeDownload()
    {
        await Run(ServerUpdatePlan.Build(false, true));

        AssertOrder("cp '/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite' '/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite.bak-", "download:");
    }

    [Fact]
    public async Task Database_NoUploadWhenMigrationFails_AndServiceIsStartedAgain()
    {
        _local.ExitCodeByPrefix["dotnet ef"] = 1;

        RunReport report = await Run(ServerUpdatePlan.Build(false, true));

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("upload file", StringComparison.Ordinal));
        Assert.DoesNotContain(_journal, entry => entry.Contains("rm -f", StringComparison.Ordinal));
        Assert.Contains(_journal, entry => entry.Contains("sudo systemctl restart mediaplayer", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Database_NoMigrationWithoutTheBackupBefore()
    {
        _remote.ExitCodeByPrefix["cp "] = 1;

        RunReport report = await Run(ServerUpdatePlan.Build(false, true));

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.Contains("dotnet ef", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Database_MissingRemoteDb_SkipsBackupAndDownload_StillMigrates()
    {
        _remote.ExitCodeByPrefix["test -f"] = 1;

        await Run(ServerUpdatePlan.Build(false, true));

        Assert.DoesNotContain(_journal, entry => entry.Contains("run: cp ", StringComparison.Ordinal));
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("download:", StringComparison.Ordinal));
        AssertOrder("dotnet ef", "upload file", "rm -f");
    }

    [Fact]
    public async Task Database_LogsTheBackupFileName()
    {
        await Run(ServerUpdatePlan.Build(false, true));

        Assert.Matches(@"Noxy\.NET\.MediaPlayer\.sqlite\.bak-\d{8}-\d{6}", string.Join("\n", _logged.Select(l => l.Text)));
    }

    [Fact]
    public async Task Database_MigrationUsesTheRepoPathsAsSingleArguments()
    {
        await Run(ServerUpdatePlan.Build(false, true));

        IReadOnlyList<string> arguments = _local.ArgumentLists.Single(a => a[0] == "ef");
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.Persistence"), arguments[arguments.ToList().IndexOf("--project") + 1]);
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.API"), arguments[arguments.ToList().IndexOf("--startup-project") + 1]);
        Assert.StartsWith("Data Source=", arguments[arguments.ToList().IndexOf("--connection") + 1]);
    }

    [Fact]
    public async Task Update_PublishOnly_HasNoDatabaseStep()
    {
        await Run(ServerUpdatePlan.Build(true, false));

        Assert.DoesNotContain(_journal, entry => entry.Contains("dotnet ef", StringComparison.Ordinal));
        Assert.DoesNotContain(_journal, entry => entry.Contains("test -f", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Update_ServiceMissing_SkipsStopAndStart()
    {
        _remote.ExitCodeByPrefix["systemctl cat"] = 1;

        RunReport report = await Run(ServerUpdatePlan.Build(true, false));

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.Contains("sudo systemctl", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Publish_UsesTheSettingsRuntime_AndTheRepoPathAsOneArgument()
    {
        await Run(ServerUpdatePlan.Build(true, false));

        IReadOnlyList<string> arguments = _local.ArgumentLists.Single(a => a[0] == "publish");
        Assert.Equal(Path.Combine(Repo, "Noxy.NET.MediaPlayer", "Noxy.NET.MediaPlayer.API"), arguments[1]);
        Assert.Equal("linux-arm64", arguments[arguments.ToList().IndexOf("-r") + 1]);
        Assert.Contains("--self-contained", arguments);
    }

    [Fact]
    public async Task Publish_Fails_WhenDotnetFails_AndUploadsNothing()
    {
        _local.ExitCodeByPrefix["dotnet publish"] = 1;

        RunReport report = await Run(ServerUpdatePlan.Build(true, true));

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("dotnet publish", report.Message);
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("upload", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Restart_RunsRestartAndIsActive()
    {
        RunReport report = await Run(ServerRestartPlan.Build());

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.Contains("run: sudo systemctl restart mediaplayer && systemctl is-active mediaplayer", _journal);
    }

    [Fact]
    public async Task Reset_PublishesThenBacksUpAndSendsAnEmptyDatabase()
    {
        RunReport report = await Run(ServerResetPlan.Build(true));

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        AssertOrder("sudo systemctl stop mediaplayer", "dotnet publish", "upload folder", "cp '/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite' '/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite.bak-",
            "dotnet ef", "upload file", "rm -f", "sudo systemctl restart mediaplayer");
        // The old database is never brought here: what is uploaded is made from the migrations alone.
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("download:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Reset_BacksUpTheWriteAheadFileToo()
    {
        await Run(ServerResetPlan.Build(false));

        Assert.Contains(_journal, entry => entry.Contains("cp '/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite-wal' '/var/lib/mediaplayer/Noxy.NET.MediaPlayer.sqlite.bak-", StringComparison.Ordinal) && entry.EndsWith("-wal'", StringComparison.Ordinal));
        Assert.DoesNotContain(_journal, entry => entry.Contains("dotnet publish", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Reset_NoBackup_NoUpload()
    {
        _remote.ExitCodeByPrefix["cp "] = 1;

        RunReport report = await Run(ServerResetPlan.Build(false));

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("upload file", StringComparison.Ordinal));
        Assert.DoesNotContain(_journal, entry => entry.Contains("rm -f", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Reset_MigrationFails_TheServerKeepsItsDatabase()
    {
        _local.ExitCodeByPrefix["dotnet ef"] = 1;

        RunReport report = await Run(ServerResetPlan.Build(false));

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("upload file", StringComparison.Ordinal));
        Assert.Contains(_journal, entry => entry.Contains("sudo systemctl restart mediaplayer", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Reset_StartsFromNothing_WhateverTheScratchFolderHolds()
    {
        string left = Path.Combine(_scratch, "db", "Noxy.NET.MediaPlayer.sqlite");
        Directory.CreateDirectory(Path.GetDirectoryName(left)!);
        await File.WriteAllTextAsync(left, "old data", TestContext.Current.CancellationToken);

        await Run(ServerResetPlan.Build(false));

        Assert.False(File.Exists(left));
    }
}
