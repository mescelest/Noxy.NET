using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Deploy.Targets;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class ServerTargetTest : IDisposable
{
    // The source of the test that cancels from inside the remote run. A field, not a using variable, because the run captures it.
    private readonly CancellationTokenSource _source = new();
    private readonly FakeRemoteSession _remote = new();
    private readonly ServerTarget _target = new(DeploySettings.Default.ServerFor(DeployApp.MediaPlayer));

    private DeployContext Context(string address = "10.0.0.2", string domain = "") => new(_remote, new FakeLocalProcess(),
        DeploySettings.Default.WithServer(DeployApp.MediaPlayer, new(address, "pi", "linux-arm64", 900, domain, "mediaplayer", 5000)), Path.GetTempPath(), _ => { });

    private DeployAction Action(string name) => _target.Actions.Single(a => a.Name == name);

    private static IReadOnlySet<string> Ticked(params string[] keys) => keys.ToHashSet();

    private static ActionInput Input(params string[] keys) => new(Ticked(keys));

    // Checking by itself must never open a question: the server has to be trusted and a key chosen.
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public void CanReadStatusQuietly_NeedsATrustedServerAndAKeyFile(bool isTrusted, bool hasKey, bool expected)
    {
        string keyFile = Path.GetTempFileName();
        DeployContext context = Context();
        ServerSettings server = context.Server with { HostKeySha256 = isTrusted ? "SHA256:abc" : null, KeyFile = hasKey ? keyFile : "" };

        Assert.Equal(expected, _target.CanReadStatusQuietly(context with { Settings = context.Settings.WithServer(DeployApp.MediaPlayer, server) }));
        File.Delete(keyFile);
    }

    [Fact]
    public void Restart_AndLogs_AreGeneralActions()
    {
        Assert.True(Action(ServerTarget.ActionRestart).IsGeneral);
        Assert.True(Action(ServerTarget.ActionLogs).IsGeneral);
        Assert.False(Action(ServerTarget.ActionUpdate).IsGeneral);
        Assert.False(Action(ServerTarget.ActionSetup).IsGeneral);
    }

    [Fact]
    public void LiveLog_IsAStream_AndRestartIsADeploy()
    {
        Assert.Equal(RunKindEnum.Stream, Action(ServerTarget.ActionLogs).Build(Input()).Kind);
        Assert.Equal(RunKindEnum.Deploy, Action(ServerTarget.ActionRestart).Build(Input()).Kind);
    }

    [Fact]
    public void Update_OffersPublishAndMigrate_BothTicked()
    {
        DeployAction update = Action(ServerTarget.ActionUpdate);

        Assert.Equal([ServerTarget.OptionPublish, ServerTarget.OptionMigrate], update.Options.Select(o => o.Key));
        Assert.All(update.Options, o => Assert.True(o.Selected));
        Assert.True(update.TakesServiceDown);
    }

    [Fact]
    public void Update_BuildsThePlanFromTheTickedOptions()
    {
        DeployAction update = Action(ServerTarget.ActionUpdate);

        DeployPlan publishOnly = update.Build(Input(ServerTarget.OptionPublish));
        DeployPlan migrateOnly = update.Build(Input(ServerTarget.OptionMigrate));

        Assert.Contains(publishOnly.Steps, s => s is PublishAppStep);
        Assert.DoesNotContain(publishOnly.Steps, s => s is MigrateDatabaseStep);
        Assert.Contains(migrateOnly.Steps, s => s is MigrateDatabaseStep);
        Assert.DoesNotContain(migrateOnly.Steps, s => s is PublishAppStep);
    }

    [Fact]
    public void Update_NothingTicked_IsRefusedWithAMessage()
    {
        DeployAction update = Action(ServerTarget.ActionUpdate);

        Assert.NotNull(update.Check(Ticked()));
        Assert.Null(update.Check(Ticked(ServerTarget.OptionMigrate)));
    }

    [Fact]
    public void Restart_HasNoOptions_AndDoesNotAskFirst()
    {
        DeployAction restart = Action(ServerTarget.ActionRestart);

        Assert.Empty(restart.Options);
        Assert.False(restart.TakesServiceDown);
        Assert.IsType<RestartServiceStep>(Assert.Single(restart.Build(Input()).Steps));
    }

    [Fact]
    public async Task Logs_EndsAsStopped_NotAsFailed_WhenCancelled()
    {
        _remote.OnRun = async (_, token) =>
        {
            await _source.CancelAsync();
            await Task.Delay(Timeout.Infinite, token);
        };

        RunReport report = await new DeployRun(new()).Run(Action(ServerTarget.ActionLogs).Build(Input()), Context(), _ => { }, _source.Token);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.Contains(_remote.Calls, c => c == "run: journalctl -u mediaplayer -f");
    }

    [Fact]
    public async Task Logs_ACommandThatFails_Fails()
    {
        _remote.ExitCodeByPrefix["journalctl"] = 1;

        RunReport report = await new DeployRun(new()).Run(Action(ServerTarget.ActionLogs).Build(Input()), Context(), _ => { }, TestContext.Current.CancellationToken);

        Assert.Equal(RunResultEnum.Failed, report.Result);
    }

    [Fact]
    public async Task Status_Active_IsGood_AndShowsTheDomain()
    {
        _remote.OutputByPrefix["systemctl is-active"] = ["active"];

        TargetStatus status = await _target.ReadStatus(Context(domain: "music.example"), CancellationToken.None);

        Assert.True(status.IsGood);
        Assert.StartsWith("Running on ", status.Headline);
        Assert.Contains("music.example", status.Headline);
        Assert.Null(status.Detail);
    }

    [Fact]
    public async Task Status_Inactive_IsNotGood()
    {
        _remote.OutputByPrefix["systemctl is-active"] = ["inactive"];
        _remote.ExitCodeByPrefix["systemctl is-active"] = 3;

        TargetStatus status = await _target.ReadStatus(Context(), CancellationToken.None);

        Assert.False(status.IsGood);
        Assert.StartsWith("Not running on ", status.Headline);
    }

    [Fact]
    public async Task Status_ServiceMissing_SaysItIsNotSetUp()
    {
        _remote.ExitCodeByPrefix["systemctl cat"] = 1;

        TargetStatus status = await _target.ReadStatus(Context(), CancellationToken.None);

        Assert.False(status.IsGood);
        Assert.StartsWith("The service does not exist yet on ", status.Headline);
    }

    [Fact]
    public async Task Status_NoServerInSettings_DoesNotTouchTheServer()
    {
        TargetStatus status = await _target.ReadStatus(Context(address: ""), CancellationToken.None);

        Assert.Equal(ServerTarget.StatusNoServer, status.Headline);
        Assert.Empty(_remote.Calls);
    }

    public void Dispose() => _source.Dispose();

    [Fact]
    public void Reset_WarnsThatEverythingIsDeleted_AndTakesTheServiceDown()
    {
        DeployAction reset = Action(ServerTarget.ActionReset);

        Assert.True(reset.TakesServiceDown);
        Assert.False(reset.IsGeneral);
        Assert.Contains("MediaPlayer", reset.Warning);
        Assert.True(Assert.Single(reset.Options).Selected);
        Assert.Null(reset.Check(Ticked()));
        Assert.Equal("Start the database over (MediaPlayer)", reset.Build(Input()).Name);
    }
}
