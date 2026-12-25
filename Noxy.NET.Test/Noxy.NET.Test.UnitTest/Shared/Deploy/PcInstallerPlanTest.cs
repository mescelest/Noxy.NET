using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class PcInstallerPlanTest : IDisposable
{
    private const string Tfm = "net11.0-windows10.0.19041.0";
    private readonly List<string> _journal = [];
    private readonly FakeLocalProcess _local;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));
    private readonly string _iscc;
    private readonly DeploySettings _settings;
    private bool _makeExe = true;
    private bool _makeSetup = true;
    private bool _installMakesExe = true;

    public PcInstallerPlanTest()
    {
        Directory.CreateDirectory(_folder);
        _iscc = Path.Combine(_folder, "ISCC.exe");
        File.WriteAllText(_iscc, "");
        _settings = DeploySettings.Default with { RepoFolder = Path.Combine(_folder, "repo"), IsccPath = _iscc };
        _local = new(_journal);
        string project = new RepoPaths(_settings.RepoFolder, DeployApp.MediaPlayer).WindowsAppProject;
        _local.OutputByPrefix[$"dotnet msbuild {project} -getProperty:NoxyWindowsTfm"] = [Tfm];
        _local.OutputByPrefix[$"dotnet msbuild {project} -getProperty:ApplicationDisplayVersion"] = ["1.2.3"];
        _local.OnRun = (file, argumentList) =>
        {
            if (file == "dotnet" && argumentList[0] == "publish" && _makeExe)
            {
                Directory.CreateDirectory(PublishFolder);
                File.WriteAllText(Path.Combine(PublishFolder, "NoxyPlayer.exe"), "");
            }

            if (file == SetupFile && _installMakesExe)
            {
                Directory.CreateDirectory(TargetFolder);
                File.WriteAllText(Path.Combine(TargetFolder, DeployApp.MediaPlayer.ExeName!), "");
            }

            if (file == _iscc && _makeSetup)
            {
                Directory.CreateDirectory(OutputFolder);
                File.WriteAllText(SetupFile, "");
            }
        };
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private string Scratch => Path.Combine(_folder, "scratch");
    private string PublishFolder => Path.Combine(Scratch, PcBuild.PublishFolderName);
    private string OutputFolder => Path.Combine(Scratch, PcBuild.OutputFolderName);
    private string SetupFile => Path.Combine(OutputFolder, DeployApp.MediaPlayer.SetupName!);
    private string TargetFolder => Path.Combine(_folder, "target");

    private Task<RunReport> Run(bool install) =>
        new DeployRun(new()).Run(PcInstallerPlan.Build(install, TargetFolder, new FakeIsccFinder(() => _iscc)), new(new FakeRemoteSession(), _local, _settings, Scratch, _ => { }), _ => { }, CancellationToken.None);

    [Fact]
    public async Task Build_RunsThePublishThenIscc_WithArgumentLists()
    {
        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        int tfm = _journal.FindIndex(e => e.EndsWith("-getProperty:NoxyWindowsTfm", StringComparison.Ordinal));
        int publish = _journal.FindIndex(e => e.StartsWith("local: dotnet publish", StringComparison.Ordinal));
        int compile = _journal.FindIndex(e => e.StartsWith("local: " + _iscc, StringComparison.Ordinal));
        Assert.True(tfm >= 0 && publish > tfm && compile > publish, string.Join("\n", _journal));
        Assert.Equal(["publish", new RepoPaths(_settings.RepoFolder, DeployApp.MediaPlayer).WindowsAppProject, "-c", "Release", "-f", Tfm, "--self-contained", "true", "-o", PublishFolder], _local.ArgumentLists[2]);
        Assert.Equal([$"/DSourceFolder={PublishFolder}", "/DAppVersion=1.2.3", $"/DOutputFolder={OutputFolder}", new RepoPaths(_settings.RepoFolder, DeployApp.MediaPlayer).InstallerScript], _local.ArgumentLists[3]);
    }

    [Fact]
    public async Task Build_ClearsWhatAnEarlierRunLeft()
    {
        Directory.CreateDirectory(PublishFolder);
        Directory.CreateDirectory(OutputFolder);
        string staleExe = Path.Combine(PublishFolder, "stale.txt");
        string staleSetup = Path.Combine(OutputFolder, "old-setup.exe");
        File.WriteAllText(staleExe, "");
        File.WriteAllText(staleSetup, "");

        await Run(false);

        Assert.False(File.Exists(staleExe));
        Assert.False(File.Exists(staleSetup));
    }

    [Fact]
    public async Task Build_MissingExe_Fails_AndMakesNoInstaller()
    {
        _makeExe = false;

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("NoxyPlayer.exe", report.Message);
        Assert.DoesNotContain(_journal, e => e.StartsWith("local: " + _iscc, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Build_MissingSetup_Fails_AndStartsNothing()
    {
        _makeSetup = false;

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains(DeployApp.MediaPlayer.SetupName!, report.Message);
        Assert.DoesNotContain(_journal, e => e.StartsWith("start:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Build_PublishFails_Fails_AndMakesNoInstaller()
    {
        _local.ExitCodeByPrefix["dotnet publish"] = 1;

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, e => e.StartsWith("local: " + _iscc, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Build_NoIscc_FailsBeforeTheLongPublish_WithTheInstallHint()
    {
        RunReport report = await new DeployRun(new()).Run(PcInstallerPlan.Build(true, TargetFolder, new FakeIsccFinder(() => null)), new(new FakeRemoteSession(), _local, _settings, Scratch, _ => { }), _ => { }, CancellationToken.None);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("winget install JRSoftware.InnoSetup", report.Message);
        Assert.DoesNotContain(_journal, e => e.StartsWith("local: dotnet", StringComparison.Ordinal));
    }


    [Fact]
    public async Task Install_RunsTheSetupSilentlyIntoTheFolder_ThenStartsTheApp()
    {
        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.Contains($"local: {SetupFile} /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /DIR={TargetFolder}", _journal);
        Assert.DoesNotContain($"start: {SetupFile}", _journal);
        AssertOrderOf($"local: {SetupFile}", $"start: {Path.Combine(TargetFolder, DeployApp.MediaPlayer.ExeName!)}");
    }

    [Fact]
    public async Task Install_SetupThatLeavesNoApp_FailsAndStartsNothing()
    {
        _installMakesExe = false;

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains(DeployApp.MediaPlayer.ExeName!, report.Message);
        Assert.DoesNotContain(_journal, e => e.StartsWith("start:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Install_SetupThatFails_StartsNothing()
    {
        _local.ExitCodeByPrefix[$"{SetupFile} "] = 5;

        RunReport report = await Run(true);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, e => e.StartsWith("start:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BuildOnly_CopiesTheInstallerIntoTheFolder_AndStartsNothing()
    {
        RunReport report = await Run(false);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.True(File.Exists(Path.Combine(TargetFolder, DeployApp.MediaPlayer.SetupName!)));
        Assert.DoesNotContain(_journal, e => e.StartsWith("start:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NoFolder_Fails_BeforeAnythingIsInstalledOrCopied()
    {
        RunReport install = await new DeployRun(new()).Run(PcInstallerPlan.Build(true, "", new FakeIsccFinder(() => _iscc)), new(new FakeRemoteSession(), _local, _settings, Scratch, _ => { }), _ => { }, CancellationToken.None);

        Assert.Equal(RunResultEnum.Failed, install.Result);
        Assert.DoesNotContain(_journal, e => e.StartsWith("start:", StringComparison.Ordinal));
    }

    private void AssertOrderOf(string first, string second)
    {
        int a = _journal.FindIndex(e => e.StartsWith(first, StringComparison.Ordinal));
        int b = _journal.FindIndex(e => e.StartsWith(second, StringComparison.Ordinal));
        Assert.True(a >= 0 && b > a, string.Join("\n", _journal));
    }
}
