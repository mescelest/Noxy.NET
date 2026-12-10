using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

// Writes the open filter after it has been quiet for a while: a burst of edits is one write of the last state.
public sealed class RecoveryScheduler(Func<Filter, Task> write, TimeSpan delay, TimeProvider timeProvider) : IDisposable
{
    private readonly Lock _lock = new();
    private ITimer? _timer;
    private Filter? _latest;
    private bool _disposed;

    public void Notify(Filter filter)
    {
        lock (_lock)
        {
            if (_disposed) return;

            _latest = filter;
            _timer?.Dispose();
            _timer = timeProvider.CreateTimer(_ => _ = Flush(), null, delay, Timeout.InfiniteTimeSpan);
        }
    }

    private async Task Flush()
    {
        Filter? filter;
        lock (_lock)
        {
            if (_disposed) return;

            filter = _latest;
            _latest = null;
        }

        if (filter is null) return;

        try
        {
            await write(filter);
        }
        catch (Exception)
        {
            // A failed write of the recovery copy must not break editing; the next change tries again.
        }
    }

    // What is still waiting is written now: closing the window within the delay of the last edit must not lose it.
    public void Dispose()
    {
        Filter? pending;
        lock (_lock)
        {
            _disposed = true;
            _timer?.Dispose();
            _timer = null;
            pending = _latest;
            _latest = null;
        }

        if (pending is null) return;

        try
        {
            write(pending).GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            // Closing must not fail because the copy could not be written.
        }
    }
}
