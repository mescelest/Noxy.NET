using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Presentation.Features.Run;
using Noxy.NET.Deploy.Presentation.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class RunServiceTest
{
    private readonly FakeDispatcher _dispatcher = new();

    private static DeployContext Context() => new(new FakeRemoteSession(), new FakeLocalProcess(), DeploySettings.Default, Path.GetTempPath(), _ => { });

    private RunService Service() => new(_dispatcher, new());

    [Fact]
    public async Task Start_RunsThePlan_AndFinishes()
    {
        List<string> journal = [];
        RunService service = Service();

        bool ran = await service.Start(new("p", [new TestStep("a", journal)], []), Context());

        Assert.True(ran);
        Assert.Equal(["a"], journal);
        Assert.Contains(_dispatcher.DispatchedList, a => a is RunStartedAction { PlanName: "p" });
        Assert.Contains(_dispatcher.DispatchedList, a => a is RunFinishedAction { Report.Result: RunResultEnum.Succeeded });
        Assert.False(service.IsRunning);
    }

    [Fact]
    public async Task Start_FirstLineOfARun_SaysItStarted_BeforeAnyStepRuns()
    {
        TaskCompletionSource release = new();
        RunService service = Service();
        Task<bool> running = service.Start(new("Build and install the phone app", [new TestStep("a", [], release.Task)], []), Context());
        await WaitUntil(() => _dispatcher.DispatchedList.OfType<RunLinesAddedAction>().Any());

        RunLinesAddedAction first = _dispatcher.DispatchedList.OfType<RunLinesAddedAction>().First();
        Assert.Equal(["Started: Build and install the phone app."], first.LineList.Select(l => l.Text));

        release.SetResult();
        await running;
    }

    [Fact]
    public async Task Start_LastLineOfARun_SaysHowItEnded()
    {
        RunService service = Service();

        await service.Start(new("p", [new TestStep("a", [], Task.FromException(new InvalidOperationException("boom")))], []), Context());

        LogLine last = _dispatcher.DispatchedList.OfType<RunLinesAddedAction>().SelectMany(a => a.LineList).Last();
        Assert.Equal(new("Failed: boom", LogLevelEnum.Error), last);
    }

    [Fact]
    public async Task Start_WhileRunning_ReturnsFalse_AndRunsNothing()
    {
        List<string> journal = [];
        TaskCompletionSource release = new();
        RunService service = Service();
        Task<bool> first = service.Start(new("p", [new TestStep("slow", journal, release.Task)], []), Context());
        await WaitUntil(() => journal.Contains("slow"));

        bool second = await service.Start(new("q", [new TestStep("other", journal)], []), Context());
        release.SetResult();
        await first;

        Assert.False(second);
        Assert.Equal(["slow"], journal);
    }

    [Fact]
    public async Task Cancel_CancelsTheTokenThePlanSees()
    {
        List<string> journal = [];
        RunService service = Service();
        Task<bool> run = service.Start(new("p", [new TestStep("wait", journal, Task.Delay(Timeout.Infinite, TestContext.Current.CancellationToken).ContinueWith(_ => { }, TestContext.Current.CancellationToken), waitOnToken: true)], []), Context());
        await WaitUntil(() => journal.Contains("wait"));

        service.CancelAll();
        await run;

        Assert.Contains(_dispatcher.DispatchedList, a => a is RunFinishedAction { Report.Result: RunResultEnum.Cancelled });
    }

    [Fact]
    public async Task Start_LogLinesAreHandedOverInBatches_AndNoneIsLost()
    {
        RunService service = Service();
        TestStep chatty = new("chatty", [], onRun: context =>
        {
            for (int i = 0; i < 500; i++) context.Log(new($"line {i}", LogLevelEnum.Info));
        });

        await service.Start(new("p", [chatty], []), Context());

        List<RunLinesAddedAction> batchList = _dispatcher.DispatchedList.OfType<RunLinesAddedAction>().ToList();
        Assert.Equal(502, batchList.Sum(b => b.LineList.Count));
        Assert.True(batchList.Count < 500);
    }

    [Fact]
    public async Task Start_AfterARun_StartsAgain()
    {
        RunService service = Service();

        await service.Start(new("p", [], []), Context());

        Assert.True(await service.Start(new("p", [], []), Context()));
    }

    private static DeployPlan Stream(string name, TestStep step) => new(name, [step], []) { Kind = RunKindEnum.Stream };

    private static RunStartedAction StartedOf(FakeDispatcher dispatcher, string planName) => dispatcher.DispatchedList.OfType<RunStartedAction>().Single(a => a.PlanName == planName);

    [Fact]
    public async Task Start_Stream_WhileADeployRuns_Runs()
    {
        List<string> journal = [];
        TaskCompletionSource release = new();
        RunService service = Service();
        Task<bool> deploy = service.Start(new("deploy", [new TestStep("slow", journal, release.Task)], []), Context());
        await WaitUntil(() => journal.Contains("slow"));

        bool ran = await service.Start(Stream("log", new("watch", journal)), Context());
        release.SetResult();
        await deploy;

        Assert.True(ran);
        Assert.Contains("watch", journal);
    }

    [Fact]
    public async Task Start_Deploy_WhileAStreamRuns_Runs()
    {
        List<string> journal = [];
        TaskCompletionSource release = new();
        RunService service = Service();
        Task<bool> stream = service.Start(Stream("log", new("watching", journal, release.Task)), Context());
        await WaitUntil(() => journal.Contains("watching"));

        bool ran = await service.Start(new("deploy", [new TestStep("go", journal)], []), Context());
        release.SetResult();
        await stream;

        Assert.True(ran);
        Assert.False(service.IsRunning);
    }

    [Fact]
    public async Task IsRunning_IsTrueOnlyForADeploy()
    {
        List<string> journal = [];
        TaskCompletionSource release = new();
        RunService service = Service();
        Task<bool> stream = service.Start(Stream("log", new("watching", journal, release.Task)), Context());
        await WaitUntil(() => journal.Contains("watching"));

        Assert.False(service.IsRunning);

        release.SetResult();
        await stream;
    }

    [Fact]
    public async Task Started_IsRaisedWithTheRunID()
    {
        RunService service = Service();
        Guid? raised = null;
        service.Started += id => raised = id;

        await service.Start(new("p", [], []), Context());

        Assert.Equal(StartedOf(_dispatcher, "p").ID, raised);
    }

    [Fact]
    public async Task Lines_OfTwoRuns_AreDispatchedUnderTheirOwnIDs()
    {
        List<string> journal = [];
        TaskCompletionSource release = new();
        RunService service = Service();
        Task<bool> first = service.Start(new("first", [new TestStep("a", journal, release.Task, onRun: c => c.Log(new("from first", LogLevelEnum.Info)))], []), Context());
        await WaitUntil(() => journal.Contains("a"));
        await service.Start(Stream("second", new("b", journal, onRun: c => c.Log(new("from second", LogLevelEnum.Info)))), Context());
        release.SetResult();
        await first;

        Guid firstID = StartedOf(_dispatcher, "first").ID;
        Guid secondID = StartedOf(_dispatcher, "second").ID;
        List<RunLinesAddedAction> lineList = _dispatcher.DispatchedList.OfType<RunLinesAddedAction>().ToList();
        Assert.Equal(["Started: first.", "from first", "Done."], lineList.Where(a => a.ID == firstID).SelectMany(a => a.LineList).Select(l => l.Text));
        Assert.Equal(["Started: second.", "from second", "Done."], lineList.Where(a => a.ID == secondID).SelectMany(a => a.LineList).Select(l => l.Text));
    }

    [Fact]
    public async Task Close_RunningDeploy_Cancels_DispatchesClosedBeforeFinished_AndFreesTheLock()
    {
        List<string> journal = [];
        RunService service = Service();
        Task<bool> run = service.Start(new("p", [new TestStep("wait", journal, waitOnToken: true)], []), Context());
        await WaitUntil(() => journal.Contains("wait"));
        Guid id = StartedOf(_dispatcher, "p").ID;

        service.Close(id);
        await run;

        List<object> list = _dispatcher.DispatchedList;
        int closed = list.FindIndex(a => a is RunClosedAction c && c.ID == id);
        int finished = list.FindIndex(a => a is RunFinishedAction { Report.Result: RunResultEnum.Cancelled });
        Assert.True(closed >= 0 && finished > closed);
        Assert.False(service.IsRunning);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (int i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition());
    }

    private class TestStep(string name, List<string> journal, Task? gate = null, bool waitOnToken = false, Action<DeployContext>? onRun = null) : DeployStep
    {
        public override string Name => name;

        public override async Task Run(DeployContext context, CancellationToken token)
        {
            journal.Add(name);
            onRun?.Invoke(context);
            if (waitOnToken) await Task.Delay(Timeout.Infinite, token);
            if (gate is not null) await gate;
        }
    }
}
