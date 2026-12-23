using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Deploy.Targets;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

// The same plans for the second application: its own paths, service, database and installer, and the MediaPlayer's nowhere.
public class MagpieDeployTest : IDisposable
{
    private const string Tfm = "net11.0-windows10.0.19041.0";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> _journal = [];
    private readonly FakeRemoteSession _remote;
    private readonly FakeLocalProcess _local;
    private readonly DeploySettings _settings;

    public MagpieDeployTest()
    {
        Directory.CreateDirectory(_folder);
        _settings = DeploySettings.Default.WithServer(DeployApp.MediaPlayer, new("10.0.0.2", "pi", "linux-arm64", 900, "music.example", "mediaplayer", 5000))
                .WithServer(DeployApp.Magpie, new("10.0.0.7", "deploy", "linux-x64", 4000, "filter.example", "magpie", 5001)) with
            {
                RepoFolder = Path.Combine(_folder, "repo"), IsccPath = Path.Combine(_folder, "ISCC.exe")
            };
        File.WriteAllText(_settings.IsccPath, "");
        _remote = new(_journal);
        _local = new(_journal);
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private string Scratch => Path.Combine(_folder, "scratch");

    private DeployContext Context() => new(_remote, _local, _settings, Scratch, _ => { }) { App = DeployApp.Magpie };

    private Task<RunReport> Run(DeployPlan plan) => new DeployRun(new()).Run(plan, Context(), _ => { }, CancellationToken.None);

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
    public async Task Update_HasTheSameOrder_WithMagpiesServiceBinaryAndDatabase()
    {
        RunReport report = await Run(ServerUpdatePlan.Build(true, true));

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        AssertOrder("sudo systemctl stop magpie", "dotnet publish", "upload folder", "chmod +x '/opt/magpie/Noxy.NET.PoE2ItemFilter.API'",
            "test -f '/var/lib/magpie/Noxy.NET.PoE2ItemFilter.sqlite'", "cp '/var/lib/magpie/Noxy.NET.PoE2ItemFilter.sqlite' '/var/lib/magpie/Noxy.NET.PoE2ItemFilter.sqlite.bak-",
            "download: /var/lib/magpie/Noxy.NET.PoE2ItemFilter.sqlite*", "dotnet ef", "upload file", "rm -f '/var/lib/magpie/Noxy.NET.PoE2ItemFilter.sqlite-wal'", "sudo systemctl restart magpie");
        Assert.DoesNotContain(_journal, entry => entry.Contains("mediaplayer", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Update_PublishesTheFilterApi_AndMigratesWithServerPersistence()
    {
        await Run(ServerUpdatePlan.Build(true, true));

        string app = Path.Combine(_settings.RepoFolder, "Noxy.NET.PoE2ItemFilter");
        IReadOnlyList<string> publish = _local.ArgumentLists.Single(a => a[0] == "publish");
        Assert.Equal(Path.Combine(app, "Noxy.NET.PoE2ItemFilter.API"), publish[1]);
        IReadOnlyList<string> ef = _local.ArgumentLists.Single(a => a[0] == "ef");
        Assert.Equal(Path.Combine(app, "Noxy.NET.PoE2ItemFilter.ServerPersistence"), ef[ef.ToList().IndexOf("--project") + 1]);
        Assert.Equal(Path.Combine(app, "Noxy.NET.PoE2ItemFilter.API"), ef[ef.ToList().IndexOf("--startup-project") + 1]);
        Assert.EndsWith("Noxy.NET.PoE2ItemFilter.sqlite", ef[ef.ToList().IndexOf("--connection") + 1]);
    }

    [Fact]
    public async Task Update_FailedMigration_UploadsNoDatabase_AndStartsMagpieAgain()
    {
        _local.ExitCodeByPrefix["dotnet ef"] = 1;

        RunReport report = await Run(ServerUpdatePlan.Build(false, true));

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, entry => entry.StartsWith("upload file", StringComparison.Ordinal));
        Assert.Contains(_journal, entry => entry.Contains("sudo systemctl restart magpie", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Pc_BuildsMagpieAndItsInstaller()
    {
        string project = new RepoPaths(_settings.RepoFolder, DeployApp.Magpie).WindowsAppProject;
        _local.OutputByPrefix[$"dotnet msbuild {project} -getProperty:NoxyWindowsTfm"] = [Tfm];
        _local.OutputByPrefix[$"dotnet msbuild {project} -getProperty:ApplicationDisplayVersion"] = ["1.0"];
        _local.OnRun = (file, argumentList) =>
        {
            if (file == "dotnet" && argumentList[0] == "publish")
            {
                Directory.CreateDirectory(PcBuild.PublishFolder(Context()));
                File.WriteAllText(Path.Combine(PcBuild.PublishFolder(Context()), "Magpie.exe"), "");
            }

            if (file == _settings.IsccPath)
            {
                Directory.CreateDirectory(PcBuild.OutputFolder(Context()));
                File.WriteAllText(PcBuild.SetupFile(Context()), "");
            }
        };

        RunReport report = await Run(PcInstallerPlan.Build(false, Path.Combine(_folder, "out"), new FakeIsccFinder(() => _settings.IsccPath)));

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.EndsWith("Magpie-Setup.exe", PcBuild.SetupFile(Context()));
        IReadOnlyList<string> iscc = _local.ArgumentLists.Last();
        Assert.Equal(Path.Combine(_settings.RepoFolder, "Noxy.NET.Deploy", "installers", "Magpie.iss"), iscc[^1]);
    }

    [Fact]
    public async Task Pc_WithoutMagpieExe_FailsAndNamesIt()
    {
        string project = new RepoPaths(_settings.RepoFolder, DeployApp.Magpie).WindowsAppProject;
        _local.OutputByPrefix[$"dotnet msbuild {project} -getProperty:NoxyWindowsTfm"] = [Tfm];
        _local.OutputByPrefix[$"dotnet msbuild {project} -getProperty:ApplicationDisplayVersion"] = ["1.0"];

        RunReport report = await Run(PcInstallerPlan.Build(false, Path.Combine(_folder, "out"), new FakeIsccFinder(() => _settings.IsccPath)));

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("Magpie.exe", report.Message);
    }

    [Fact]
    public void Targets_NameTheirPlansAfterTheApp_AndOfferThePackagesTheAppNeeds()
    {
        ServerTarget media = new(_settings.ServerFor(DeployApp.MediaPlayer));
        ServerTarget magpie = new(_settings.ServerFor(DeployApp.Magpie));

        Assert.Equal("Upgrade the server (Magpie)", magpie.Actions.Single(a => a.Name == ServerTarget.ActionUpdate).Build(new(new HashSet<string> { ServerTarget.OptionPublish })).Name);
        Assert.Equal("Upgrade the server (MediaPlayer)", media.Actions.Single(a => a.Name == ServerTarget.ActionUpdate).Build(new(new HashSet<string> { ServerTarget.OptionPublish })).Name);
        Assert.Equal("Install packages (ffmpeg and Caddy)", media.Actions.Single(a => a.Name == ServerTarget.ActionSetup).Options.First(o => o.Key == SetupScript.PartPackages).Name);
        Assert.Equal("Install packages (Caddy)", magpie.Actions.Single(a => a.Name == ServerTarget.ActionSetup).Options.First(o => o.Key == SetupScript.PartPackages).Name);
    }

    [Fact]
    public void Magpie_WithoutADomain_HasNoPackagesOption()
    {
        DeploySettings settings = _settings.WithServer(DeployApp.Magpie, _settings.ServerFor(DeployApp.Magpie) with { Domain = "" });

        ServerTarget magpie = new(settings.ServerFor(DeployApp.Magpie));

        Assert.DoesNotContain(magpie.Actions.Single(a => a.Name == ServerTarget.ActionSetup).Options, o => o.Key == SetupScript.PartPackages);
    }
}
