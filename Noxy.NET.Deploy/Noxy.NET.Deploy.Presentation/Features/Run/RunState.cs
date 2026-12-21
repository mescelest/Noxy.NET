using Fluxor;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Presentation.Features.Run;

public record StepView(string Name, StepStateEnum State, bool IsFinally);

// One run on the Runs page: its steps, its log and how it ended.
public record RunView(Guid ID, string PlanName, RunKindEnum Kind, bool IsRunning, IReadOnlyList<StepView> StepList, IReadOnlyList<LogLine> LineList, RunResultEnum? Result, string? Message);

// The runs of this session, a tab each, and the one that is shown. A deploy runs one at a time; a stream (the live log) runs beside it.
[FeatureState]
public record RunState
{
    // The log of a run keeps the newest lines: a log that never stops (journalctl -f) must not grow without end.
    public const int MaxLines = 5000;

    // A line longer than this is cut: one huge line must not freeze the window.
    public const int MaxLineLength = 2000;

    public IReadOnlyList<RunView> RunList { get; init; } = [];
    public Guid? SelectedID { get; init; }

    // A deploy is going: what the buttons that start one wait for.
    public bool IsRunning => RunList.Any(run => run.Kind == RunKindEnum.Deploy && run.IsRunning);

    public RunView? Selected => RunList.FirstOrDefault(run => run.ID == SelectedID);
}

public record RunStartedAction(Guid ID, string PlanName, RunKindEnum Kind, IReadOnlyList<string> StepNames, IReadOnlyList<string> FinallyNames);
public record RunStepChangedAction(Guid ID, StepReport Report);
public record RunLinesAddedAction(Guid ID, IReadOnlyList<LogLine> LineList);
public record RunFinishedAction(Guid ID, RunReport Report);
public record RunSelectedAction(Guid ID);
public record RunClosedAction(Guid ID);

public static class RunReducers
{
    private const string Cut = "…";

    [ReducerMethod]
    public static RunState ReduceStarted(RunState state, RunStartedAction action)
    {
        List<StepView> stepList = [];
        stepList.AddRange(action.StepNames.Select(name => new StepView(name, StepStateEnum.Waiting, false)));
        stepList.AddRange(action.FinallyNames.Select(name => new StepView(name, StepStateEnum.Waiting, true)));
        RunView run = new(action.ID, action.PlanName, action.Kind, true, stepList, [], null, null);
        return state with { RunList = [.. state.RunList, run], SelectedID = action.ID };
    }

    [ReducerMethod]
    public static RunState ReduceStepChanged(RunState state, RunStepChangedAction action) => Change(state, action.ID, run =>
    {
        int stepCount = run.StepList.Count(step => !step.IsFinally);
        int at = action.Report.IsFinally ? stepCount + action.Report.Index : action.Report.Index;
        if (at < 0 || at >= run.StepList.Count) return run;

        List<StepView> stepList = [.. run.StepList];
        stepList[at] = stepList[at] with { State = action.Report.State };
        return run with { StepList = stepList };
    });

    [ReducerMethod]
    public static RunState ReduceLinesAdded(RunState state, RunLinesAddedAction action) => Change(state, action.ID, run =>
    {
        IEnumerable<LogLine> all = run.LineList.Concat(action.LineList.Select(Shorten));
        int excess = run.LineList.Count + action.LineList.Count - RunState.MaxLines;
        return run with { LineList = (excess > 0 ? all.Skip(excess) : all).ToList() };
    });

    [ReducerMethod]
    public static RunState ReduceFinished(RunState state, RunFinishedAction action) =>
        Change(state, action.ID, run => run with { IsRunning = false, Result = action.Report.Result, Message = action.Report.Message });

    [ReducerMethod]
    public static RunState ReduceSelected(RunState state, RunSelectedAction action) =>
        state.RunList.Any(run => run.ID == action.ID) ? state with { SelectedID = action.ID } : state;

    // The tab goes. When it was the shown one, the tab that takes its place is shown; none is left when it was the only one.
    [ReducerMethod]
    public static RunState ReduceClosed(RunState state, RunClosedAction action)
    {
        int index = state.RunList.ToList().FindIndex(run => run.ID == action.ID);
        if (index < 0) return state;

        List<RunView> runList = [.. state.RunList];
        runList.RemoveAt(index);
        if (state.SelectedID != action.ID) return state with { RunList = runList };

        Guid? selected = runList.Count == 0 ? null : runList[Math.Min(index, runList.Count - 1)].ID;
        return state with { RunList = runList, SelectedID = selected };
    }

    // An action for a run that is not in the list (its tab was closed while it ended) changes nothing.
    private static RunState Change(RunState state, Guid id, Func<RunView, RunView> change)
    {
        int index = state.RunList.ToList().FindIndex(run => run.ID == id);
        if (index < 0) return state;

        RunView changed = change(state.RunList[index]);
        if (changed == state.RunList[index]) return state;

        List<RunView> runList = [.. state.RunList];
        runList[index] = changed;
        return state with { RunList = runList };
    }

    private static LogLine Shorten(LogLine line) =>
        line.Text.Length > RunState.MaxLineLength ? line with { Text = line.Text[..RunState.MaxLineLength] + Cut } : line;
}
