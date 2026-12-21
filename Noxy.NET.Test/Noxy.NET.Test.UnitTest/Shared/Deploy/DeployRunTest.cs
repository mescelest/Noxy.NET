using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class DeployRunTest : IDisposable
{
    // The source of the tests that cancel from inside a step. A field, not a using variable, because the step captures it.
    private readonly CancellationTokenSource _source = new();
    private readonly List<string> _journal = [];
    private readonly List<StepReport> _reportList = [];
    private readonly SecretMasker _masker = new();

    private DeployContext Context(Action<LogLine>? log = null) => new(new FakeRemoteSession(), new FakeLocalProcess(), DeploySettings.Default, Path.GetTempPath(), log ?? (_ => { }));

    private Task<RunReport> Run(DeployPlan plan, CancellationToken token = default, Action<LogLine>? log = null) =>
        new DeployRun(_masker).Run(plan, Context(log), _reportList.Add, token);

    private Step Ok(string name) => new(name, _journal, () => Task.CompletedTask);
    private Step Fails(string name, string message = "boom") => new(name, _journal, () => throw new DeployStepException(message));

    [Fact]
    public async Task Run_RunsStepsInOrder()
    {
        RunReport report = await Run(new("p", [Ok("a"), Ok("b"), Ok("c")], []), TestContext.Current.CancellationToken);

        Assert.Equal(RunResultEnum.Succeeded, report.Result);
        Assert.Equal(["a", "b", "c"], _journal);
        Assert.Equal(StepStateEnum.Done, _reportList.Last(r => r.Index == 2).State);
    }

    [Fact]
    public async Task Run_StopsAtFirstFailure_AndSkipsTheRest()
    {
        RunReport report = await Run(new("p", [Ok("a"), Fails("b"), Ok("c")], []), TestContext.Current.CancellationToken);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Equal("boom", report.Message);
        Assert.Equal(["a", "b"], _journal);
        Assert.Equal(StepStateEnum.Failed, _reportList.Last(r => r.Index == 1).State);
        Assert.Equal(StepStateEnum.Skipped, _reportList.Last(r => r.Index == 2).State);
    }

    [Fact]
    public async Task Run_FinallyRunsAfterFailure()
    {
        await Run(new("p", [Fails("a")], [Ok("start")]), TestContext.Current.CancellationToken);

        Assert.Equal(["a", "start"], _journal);
    }

    [Fact]
    public async Task Run_FinallyRunsAfterCancel()
    {
        Step cancelling = new("a", _journal, () =>
        {
            _source.Cancel();
            return Task.CompletedTask;
        });

        RunReport report = await Run(new("p", [cancelling, Ok("b")], [Ok("start")]), _source.Token);

        Assert.Equal(RunResultEnum.Cancelled, report.Result);
        Assert.Equal(["a", "start"], _journal);
        Assert.Equal(StepStateEnum.Skipped, _reportList.Last(r => r.Index == 1 && !r.IsFinally).State);
    }

    [Fact]
    public async Task Run_CancelBeforeTheFirstStep_ReportsCancelled()
    {
        using CancellationTokenSource source = new();
        await source.CancelAsync();

        RunReport report = await Run(new("p", [Ok("a")], []), source.Token);

        Assert.Equal(RunResultEnum.Cancelled, report.Result);
        Assert.Empty(_journal);
    }

    [Fact]
    public async Task Run_CancelDuringAStep_ThatObservesTheToken_ReportsCancelled()
    {
        Step waiting = new("a", _journal, async token =>
        {
            _source.Cancel();
            await Task.Delay(Timeout.Infinite, token);
        });

        RunReport report = await Run(new("p", [waiting], [Ok("start")]), _source.Token);

        Assert.Equal(RunResultEnum.Cancelled, report.Result);
        Assert.Equal(["a", "start"], _journal);
    }

    [Fact]
    public async Task Run_StepThatCannotCancel_GetsANonCancellableToken_AndRunsToItsEnd()
    {
        bool canBeCancelled = true;
        Step database = new("db", _journal, async token =>
        {
            _source.Cancel();
            canBeCancelled = token.CanBeCanceled;
            await Task.Yield();
            token.ThrowIfCancellationRequested();
        }) { CanCancelOverride = false };

        RunReport report = await Run(new("p", [database, Ok("after")], []), _source.Token);

        Assert.False(canBeCancelled);
        Assert.Equal(StepStateEnum.Done, _reportList.Last(r => r.Index == 0).State);
        Assert.Equal(RunResultEnum.Cancelled, report.Result);
        Assert.Equal(["db"], _journal);
    }

    [Fact]
    public async Task Run_FinallyFails_AfterFailure_KeepsFirstMessage()
    {
        RunReport report = await Run(new("p", [Fails("a", "first")], [Fails("start", "second")]), TestContext.Current.CancellationToken);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("first", report.Message);
        Assert.Contains("second", report.Message);
        Assert.Contains("failed too", report.Message);
    }

    [Fact]
    public async Task Run_FinallyFailsOnGoodRun_Fails_AndSaysTheServiceMayBeStopped()
    {
        Step start = Fails("start", "no connection");
        start.MayLeaveServiceStoppedOverride = true;

        RunReport report = await Run(new("p", [Ok("a")], [start]), TestContext.Current.CancellationToken);

        Assert.Equal(RunResultEnum.Failed, report.Result);
        Assert.Contains("no connection", report.Message);
        Assert.Contains("the service may still be stopped", report.Message);
    }

    [Fact]
    public async Task Run_MasksSecretsInMessageAndLog()
    {
        _masker.Add("hunter2");
        List<LogLine> logged = [];
        Step leaking = new("a", _journal, () => throw new DeployStepException("the password hunter2 failed"));
        Step chatty = new("b", _journal, () => Task.CompletedTask) { OnRun = context => context.Log(new("token hunter2", LogLevelEnum.Info)) };

        RunReport failed = await Run(new("p", [leaking], []), TestContext.Current.CancellationToken);
        await Run(new("p", [chatty], []), token: TestContext.Current.CancellationToken, log: logged.Add);

        Assert.DoesNotContain("hunter2", failed.Message);
        Assert.Contains("••••", failed.Message);
        Assert.Equal("token ••••", Assert.Single(logged).Text);
    }

    // A step for the tests: records its name, then does what the test says.
    public void Dispose() => _source.Dispose();

    private class Step : DeployStep
    {
        private readonly string _name;
        private readonly List<string> _journal;
        private readonly Func<CancellationToken, Task> _work;

        public Step(string name, List<string> journal, Func<Task> work) : this(name, journal, _ => work()) { }

        public Step(string name, List<string> journal, Func<CancellationToken, Task> work)
        {
            _name = name;
            _journal = journal;
            _work = work;
        }

        public bool CanCancelOverride { get; init; } = true;
        public bool MayLeaveServiceStoppedOverride { get; set; }
        public Action<DeployContext>? OnRun { get; init; }

        public override string Name => _name;
        public override bool CanCancel => CanCancelOverride;
        public override bool MayLeaveServiceStopped => MayLeaveServiceStoppedOverride;

        public override async Task Run(DeployContext context, CancellationToken token)
        {
            _journal.Add(_name);
            OnRun?.Invoke(context);
            await _work(token);
        }
    }
}
