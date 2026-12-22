using Fluxor;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Plans;
using Noxy.NET.Deploy.Presentation.Features.Run;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Presentation.Services;

// Runs plans and keeps the screen's state up to date. One deploy at a time; a stream (the live log) runs beside it and takes no lock.
// Log lines are handed over in batches, per run, so a command that never stops talking cannot flood the window.
public class RunService(IDispatcher dispatcher, SecretMasker masker)
{
    private static readonly TimeSpan FlushEvery = TimeSpan.FromMilliseconds(100);

    private readonly object _gate = new();
    private readonly Dictionary<Guid, CancellationTokenSource> _sourceMap = [];
    private readonly Dictionary<Guid, List<LogLine>> _pendingMap = [];
    private bool _isDeployRunning;

    // Raised once a run has been added to the state, so the window can show the Runs page.
    public event Action<Guid>? Started;

    // A deploy is going. A stream does not count.
    public bool IsRunning
    {
        get
        {
            lock (_gate) return _isDeployRunning;
        }
    }

    // Runs the plan to its end. False, and nothing run, when it is a deploy and a deploy is going already.
    public async Task<bool> Start(DeployPlan plan, DeployContext context)
    {
        bool isDeploy = plan.Kind == RunKindEnum.Deploy;
        Guid id = Guid.NewGuid();
        CancellationTokenSource source = new();
        lock (_gate)
        {
            if (isDeploy && _isDeployRunning) return false;
            if (isDeploy) _isDeployRunning = true;
            _sourceMap[id] = source;
            _pendingMap[id] = [];
        }

        dispatcher.Dispatch(new RunStartedAction(id, plan.Name, plan.Kind, plan.Steps.Select(s => s.Name).ToList(), plan.Finally.Select(s => s.Name).ToList()));
        // A run is never a blank tab, however long its first step takes to say something.
        Add(id, new($"Started: {plan.Name}.", LogLevelEnum.Info));
        Flush(id);
        Started?.Invoke(id);

        Timer flusher = new(_ => Flush(id), null, FlushEvery, FlushEvery);
        RunReport report;
        try
        {
            DeployContext logged = context with { Log = line => Add(id, line) };
            report = await new DeployRun(masker).Run(plan, logged, step => dispatcher.Dispatch(new RunStepChangedAction(id, step)), source.Token);
        }
        catch (Exception e)
        {
            report = new(RunResultEnum.Failed, masker.Mask(e.Message));
        }

        // The last line says how it ended.
        Add(id, Ending(report));
        await flusher.DisposeAsync();
        Flush(id);
        dispatcher.Dispatch(new RunFinishedAction(id, report));
        lock (_gate)
        {
            _sourceMap.Remove(id);
            _pendingMap.Remove(id);
            if (isDeploy) _isDeployRunning = false;
        }

        source.Dispose();
        return true;
    }

    public void Cancel(Guid id)
    {
        lock (_gate)
        {
            if (_sourceMap.TryGetValue(id, out CancellationTokenSource? source)) source.Cancel();
        }
    }

    public void CancelAll()
    {
        lock (_gate)
        {
            foreach (CancellationTokenSource source in _sourceMap.Values) source.Cancel();
        }
    }

    // The tab goes. A run that is going is cancelled first; what it still reports reaches no tab.
    public void Close(Guid id)
    {
        Cancel(id);
        dispatcher.Dispatch(new RunClosedAction(id));
    }

    private static LogLine Ending(RunReport report) => report.Result switch
    {
        RunResultEnum.Succeeded => new("Done.", LogLevelEnum.Info),
        RunResultEnum.Failed => new($"Failed: {report.Message}", LogLevelEnum.Error),
        RunResultEnum.Cancelled => new("Cancelled.", LogLevelEnum.Warning),
        _ => throw new ArgumentOutOfRangeException(nameof(report), report.Result, "A run ends succeeded, failed or cancelled.")
    };

    private void Add(Guid id, LogLine line)
    {
        lock (_gate)
        {
            if (_pendingMap.TryGetValue(id, out List<LogLine>? pending)) pending.Add(line);
        }
    }

    private void Flush(Guid id)
    {
        List<LogLine> batch;
        lock (_gate)
        {
            if (!_pendingMap.TryGetValue(id, out List<LogLine>? pending) || pending.Count == 0) return;
            batch = [.. pending];
            pending.Clear();
        }

        dispatcher.Dispatch(new RunLinesAddedAction(id, batch));
    }
}
