using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Deploy.Targets;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class ServerSetupPlanTest : IDisposable
{
    private readonly List<string> _journal = [];
    private readonly FakeRemoteSession _remote;
    private readonly FakeLocalProcess _local;
    private readonly string _scratch = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));
    private readonly List<LogLine> _logged = [];

    public ServerSetupPlanTest()
    {
        _remote = new(_journal);
        _local = new(_journal);
    }

    public void Dispose()
    {
        if (Directory.Exists(_scratch)) Directory.Delete(_scratch, true);
    }

    private static ServerSettings Server(string domain = "") => new("10.0.0.2", "pi", "linux-arm64", 900, domain, "mediaplayer", 5000);

    private DeployContext Context(ServerSettings server) => new(_remote, _local, DeploySettings.Default.WithServer(DeployApp.MediaPlayer, server) with { RepoFolder = @"D:\C# Projects\Noxy.NET" }, _scratch, _logged.Add);

    private static IReadOnlySet<string> Parts(params string[] keys) => keys.ToHashSet();

    [Fact]
    public void WithDeploy_StopsFirst_AndStartsInFinally()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server(), Parts(SetupScript.PartService, ServerSetupPlan.PartDeploy), "a@b.c");

        Assert.IsType<StopServiceStep>(plan.Steps[0]);
        Assert.Contains(plan.Steps, s => s is RunSetupScriptStep);
        Assert.Contains(plan.Steps, s => s is PublishAppStep);
        Assert.Contains(plan.Steps, s => s is MigrateDatabaseStep);
        Assert.IsType<StartServiceStep>(Assert.Single(plan.Finally));
    }

    [Fact]
    public void WithoutDeploy_ServiceIsNotStartedAgain_AndNothingIsPublished()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server(), Parts(SetupScript.PartPackages), "a@b.c");

        Assert.Empty(plan.Finally);
        Assert.DoesNotContain(plan.Steps, s => s is PublishAppStep or MigrateDatabaseStep);
    }

    [Fact]
    public void EveryPartAndEveryDatabaseStage_IsAStepOfItsOwn()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server("music.example"), Parts(SetupScript.PartPackages, SetupScript.PartSwap, SetupScript.PartService, SetupScript.PartHttps, ServerSetupPlan.PartDeploy), "a@b.c");

        Assert.Equal([
            "Stop the service", "Install packages", "Make the swap file", "Create the secrets file and the service", "Set up HTTPS", "Publish the app", "Upload the app",
            "Make the app executable", "Back up and download the database", "Migrate the database", "Upload the database"
        ], plan.Steps.Select(x => x.Name));
    }

    // Nothing is installed before every value the script would use has been checked.
    [Fact]
    public async Task ABadUserName_FailsTheFirstPart_BeforeAnythingIsSent()
    {
        ServerSettings server = Server() with { User = "Not A User" };
        DeployPlan plan = ServerSetupPlan.Build(server, Parts(SetupScript.PartPackages, SetupScript.PartService), "a@b.c");

        RunReport report = await new DeployRun(new()).Run(plan, Context(server), _ => { }, CancellationToken.None);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Empty(_journal);
    }

    [Fact]
    public void WithoutScriptParts_NoScriptStep()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server(), Parts(ServerSetupPlan.PartDeploy), "a@b.c");

        Assert.DoesNotContain(plan.Steps, s => s is RunSetupScriptStep);
    }

    [Fact]
    public async Task ScriptStep_UploadsTheScript_RestrictsIt_RunsIt_AndRemovesIt()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server(), Parts(SetupScript.PartService), "admin@example.com");

        RunReport report = await new DeployRun(new()).Run(plan, Context(Server()), _ => { }, CancellationToken.None);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        int upload = _journal.FindIndex(e => e.StartsWith("upload file", StringComparison.Ordinal) && e.EndsWith("-> /tmp/mediaplayer-setup.sh", StringComparison.Ordinal));
        int restrict = _journal.FindIndex(e => e == "run: chmod 600 /tmp/mediaplayer-setup.sh");
        int run = _journal.FindIndex(e => e.StartsWith("run: bash /tmp/mediaplayer-setup.sh", StringComparison.Ordinal));
        Assert.True(upload >= 0 && restrict > upload && run > restrict, string.Join("\n", _journal));
        Assert.Contains("rm -f /tmp/mediaplayer-setup.sh", _journal[run]);
        string script = _remote.UploadedTextByRemote["/tmp/mediaplayer-setup.sh"];
        Assert.Contains("admin@example.com", script);
        Assert.DoesNotContain("\r", script);
        Assert.False(script.StartsWith('\uFEFF'), "no byte order mark");
        Assert.False(File.Exists(Path.Combine(_scratch, "setup.sh")), "the local copy holds the secrets and is removed");
    }

    [Fact]
    public async Task ScriptStep_MakesANewSecretEachRun()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server(), Parts(SetupScript.PartService), "a@b.c");
        DeployRun run = new(new());

        await run.Run(plan, Context(Server()), _ => { }, CancellationToken.None);
        string first = _remote.UploadedTextByRemote["/tmp/mediaplayer-setup.sh"];
        await run.Run(plan, Context(Server()), _ => { }, CancellationToken.None);
        string second = _remote.UploadedTextByRemote["/tmp/mediaplayer-setup.sh"];

        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task ScriptFails_StopsBeforePublishing_AndStartsTheServiceAgain()
    {
        _remote.ExitCodeByPrefix["bash /tmp/mediaplayer-setup.sh"] = 1;
        DeployPlan plan = ServerSetupPlan.Build(Server(), Parts(SetupScript.PartService, ServerSetupPlan.PartDeploy), "a@b.c");

        RunReport report = await new DeployRun(new()).Run(plan, Context(Server()), _ => { }, CancellationToken.None);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.DoesNotContain(_journal, e => e.Contains("dotnet publish", StringComparison.Ordinal));
        Assert.Contains(_journal, e => e.Contains("sudo systemctl restart mediaplayer", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Notes_Https_NameThePortsAndTheDomain()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server("music.example"), Parts(SetupScript.PartHttps), "a@b.c");

        await new DeployRun(new()).Run(plan, Context(Server("music.example")), _ => { }, CancellationToken.None);

        string log = string.Join("\n", _logged.Select(l => l.Text));
        Assert.Contains("ports 80 and 443", log);
        Assert.Contains("music.example", log);
    }

    [Fact]
    public async Task Notes_ServiceWithoutDomain_WarnsAboutPlainHttp()
    {
        DeployPlan plan = ServerSetupPlan.Build(Server(), Parts(SetupScript.PartService), "a@b.c");

        await new DeployRun(new()).Run(plan, Context(Server()), _ => { }, CancellationToken.None);

        Assert.Contains(_logged, l => l.Level == LogLevelEnum.Warning && l.Text.Contains("Plain HTTP", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NeedsAdminEmail_OnlyWhenTheSecretsFileIsMissing()
    {
        Assert.False(await ServerTarget.NeedsAdminEmail(Context(Server()), CancellationToken.None));

        _remote.ExitCodeByPrefix["test -f"] = 1;

        Assert.True(await ServerTarget.NeedsAdminEmail(Context(Server()), CancellationToken.None));
        Assert.Contains("run: test -f '/etc/mediaplayer.env'", _journal);
    }
}
