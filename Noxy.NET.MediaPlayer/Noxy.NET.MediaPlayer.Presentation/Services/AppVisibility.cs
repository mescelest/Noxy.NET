namespace Noxy.NET.MediaPlayer.Presentation.Services;

// Whether the app is on screen. Android ends an app that goes on using the processor in the background, so what only serves the screen stops while it is hidden.
public class AppVisibility(TimeProvider time)
{
    private readonly Lock _lock = new();
    private CancellationTokenSource _hiddenSource = new();
    private TaskCompletionSource? _shownSource;

    public event Action? Shown;

    public bool IsVisible
    {
        get
        {
            lock (_lock) return _shownSource is null;
        }
    }

    public void Hide()
    {
        CancellationTokenSource hidden;
        lock (_lock)
        {
            if (_shownSource is not null) return;

            _shownSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
            hidden = _hiddenSource;
        }

        hidden.Cancel();
    }

    public void Show()
    {
        TaskCompletionSource shown;
        lock (_lock)
        {
            if (_shownSource is null) return;

            shown = _shownSource;
            _shownSource = null;
            _hiddenSource = new();
        }

        shown.SetResult();
        Shown?.Invoke();
    }

    // Ticks every period while the app is visible, and at once when it becomes visible again. No timer runs while it is hidden. Ends only by cancellation.
    public async Task TickWhileVisible(TimeSpan period, Func<Task> tick, CancellationToken token)
    {
        bool wasHidden = false;
        while (true)
        {
            token.ThrowIfCancellationRequested();

            Task? shown;
            CancellationToken hidden;
            lock (_lock)
            {
                shown = _shownSource?.Task;
                hidden = _hiddenSource.Token;
            }

            if (shown is not null)
            {
                wasHidden = true;
                await shown.WaitAsync(token);
                continue;
            }

            if (wasHidden) await tick();

            using CancellationTokenSource source = CancellationTokenSource.CreateLinkedTokenSource(token, hidden);
            using PeriodicTimer timer = new(period, time);
            try
            {
                while (await timer.WaitForNextTickAsync(source.Token)) await tick();
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                wasHidden = true;
            }
        }
    }
}
