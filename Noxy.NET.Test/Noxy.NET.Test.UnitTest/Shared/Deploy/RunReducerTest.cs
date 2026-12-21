using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Presentation.Features.Run;

namespace Noxy.NET.Test.Shared.Deploy;

public class RunReducerTest
{
    private static RunState Started(RunState? state = null, Guid? id = null, RunKindEnum kind = RunKindEnum.Deploy, string name = "Update") =>
        RunReducers.ReduceStarted(state ?? new(), new(id ?? Guid.NewGuid(), name, kind, ["a", "b"], ["start"]));

    private static LogLine Line(string text) => new(text, LogLevelEnum.Info);

    private static RunView Of(RunState state, Guid id) => state.RunList.Single(r => r.ID == id);

    [Fact]
    public void Started_AddsARun_WithStepsWaiting_FinallyLast_AndSelectsIt()
    {
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        RunState state = Started(Started(id: first), second, name: "Restart");

        Assert.Equal([first, second], state.RunList.Select(r => r.ID));
        Assert.Equal(second, state.SelectedID);
        RunView run = Of(state, first);
        Assert.True(run.IsRunning);
        Assert.Equal(["a", "b", "start"], run.StepList.Select(s => s.Name));
        Assert.All(run.StepList, s => Assert.Equal(StepStateEnum.Waiting, s.State));
        Assert.Equal([false, false, true], run.StepList.Select(s => s.IsFinally));
    }

    [Fact]
    public void StepChanged_ChangesOnlyTheNamedRun_AndAFinallyStepByItsOwnIndex()
    {
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        RunState state = Started(Started(id: first), second);

        state = RunReducers.ReduceStepChanged(state, new(first, new(1, false, StepStateEnum.Running)));
        state = RunReducers.ReduceStepChanged(state, new(first, new(0, true, StepStateEnum.Done)));

        Assert.Equal([StepStateEnum.Waiting, StepStateEnum.Running, StepStateEnum.Done], Of(state, first).StepList.Select(s => s.State));
        Assert.All(Of(state, second).StepList, s => Assert.Equal(StepStateEnum.Waiting, s.State));
    }

    [Fact]
    public void StepChanged_OutOfRange_ChangesNothing()
    {
        Guid id = Guid.NewGuid();
        RunState state = Started(id: id);

        Assert.Equal(state, RunReducers.ReduceStepChanged(state, new(id, new(9, false, StepStateEnum.Done))));
    }

    [Fact]
    public void LinesAdded_GoToTheNamedRunOnly()
    {
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        RunState state = Started(Started(id: first), second);

        state = RunReducers.ReduceLinesAdded(state, new(second, [Line("x")]));

        Assert.Empty(Of(state, first).LineList);
        Assert.Equal(["x"], Of(state, second).LineList.Select(l => l.Text));
    }

    [Fact]
    public void Lines_AreCappedPerRun_KeepingTheNewest()
    {
        Guid id = Guid.NewGuid();
        RunState state = Started(id: id);
        state = RunReducers.ReduceLinesAdded(state, new(id, Enumerable.Range(0, 4990).Select(i => Line($"l{i}")).ToList()));
        state = RunReducers.ReduceLinesAdded(state, new(id, Enumerable.Range(4990, 20).Select(i => Line($"l{i}")).ToList()));

        RunView run = Of(state, id);
        Assert.Equal(RunState.MaxLines, run.LineList.Count);
        Assert.Equal("l5009", run.LineList[^1].Text);
        Assert.Equal("l10", run.LineList[0].Text);
    }

    [Fact]
    public void Lines_AreCut_WhenTooLong()
    {
        Guid id = Guid.NewGuid();
        RunState state = RunReducers.ReduceLinesAdded(Started(id: id), new(id, [Line(new string('x', 5000))]));

        Assert.Equal(RunState.MaxLineLength + 1, Of(state, id).LineList.Single().Text.Length);
    }

    [Fact]
    public void Finished_KeepsStepsAndLines_AndSetsTheResult()
    {
        Guid id = Guid.NewGuid();
        RunState state = RunReducers.ReduceLinesAdded(Started(id: id), new(id, [Line("x")]));

        state = RunReducers.ReduceFinished(state, new(id, new(RunResultEnum.Failed, "boom")));

        RunView run = Of(state, id);
        Assert.False(run.IsRunning);
        Assert.Equal(RunResultEnum.Failed, run.Result);
        Assert.Equal("boom", run.Message);
        Assert.Single(run.LineList);
        Assert.Equal(3, run.StepList.Count);
    }

    [Fact]
    public void IsRunning_IsTrueOnlyForARunningDeploy()
    {
        Guid stream = Guid.NewGuid();
        Guid deploy = Guid.NewGuid();
        RunState state = Started(id: stream, kind: RunKindEnum.Stream);
        Assert.False(state.IsRunning);

        state = Started(state, deploy);
        Assert.True(state.IsRunning);

        state = RunReducers.ReduceFinished(state, new(deploy, new(RunResultEnum.Succeeded, null)));
        Assert.False(state.IsRunning);
    }

    [Fact]
    public void Closed_RemovesTheRun_AndSelectsTheNeighbour()
    {
        Guid[] id = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        RunState state = Started(Started(Started(id: id[0]), id[1]), id[2]);
        state = RunReducers.ReduceSelected(state, new(id[1]));

        state = RunReducers.ReduceClosed(state, new(id[1]));

        Assert.Equal([id[0], id[2]], state.RunList.Select(r => r.ID));
        Assert.Equal(id[2], state.SelectedID);
    }

    [Fact]
    public void Closed_TheLastRun_SelectsThePreviousOne_AndTheOnlyRunSelectsNothing()
    {
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        RunState state = RunReducers.ReduceClosed(Started(Started(id: first), second), new(second));
        Assert.Equal(first, state.SelectedID);

        state = RunReducers.ReduceClosed(state, new(first));
        Assert.Empty(state.RunList);
        Assert.Null(state.SelectedID);
        Assert.Null(state.Selected);
    }

    [Fact]
    public void Closed_AnotherRun_KeepsTheSelection()
    {
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        RunState state = Started(Started(id: first), second);

        state = RunReducers.ReduceClosed(state, new(first));

        Assert.Equal(second, state.SelectedID);
    }

    [Fact]
    public void Selected_UnknownID_ChangesNothing()
    {
        RunState state = Started();

        Assert.Equal(state, RunReducers.ReduceSelected(state, new(Guid.NewGuid())));
    }

    [Fact]
    public void Actions_ForAClosedRun_ChangeNothing()
    {
        Guid gone = Guid.NewGuid();
        RunState state = Started();

        Assert.Equal(state, RunReducers.ReduceStepChanged(state, new(gone, new(0, false, StepStateEnum.Done))));
        Assert.Equal(state, RunReducers.ReduceLinesAdded(state, new(gone, [Line("x")])));
        Assert.Equal(state, RunReducers.ReduceFinished(state, new(gone, new(RunResultEnum.Succeeded, null))));
    }
}
