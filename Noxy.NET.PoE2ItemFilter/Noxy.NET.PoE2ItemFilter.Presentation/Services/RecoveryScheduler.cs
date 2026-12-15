using Noxy.NET.PoE2ItemFilter.Domain.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

// Writes the library after it has been quiet for a while: a burst of edits is one write of the last state.
public sealed class RecoveryScheduler(Func<Library, Task> write, TimeSpan delay, TimeProvider timeProvider) : IDisposable
{
    private readonly Lock _lock = new();
    private ITimer? _timer;
    private Library? _latest;
    private bool _disposed;

    public void Notify(Library library)
    {
        lock (_lock)
        {
            if (_disposed) return;

            _latest = library;
            _timer?.Dispose();
            _timer = timeProvider.CreateTimer(state => _ = Flush(), null, delay, Timeout.InfiniteTimeSpan);
        }
    }

    public async Task Flush()
    {
        Library? library;
        lock (_lock)
        {
            if (_disposed) return;

            library = _latest;
            _latest = null;
        }

        if (library is null) return;

        try
        {
            await write(library);
        }
        catch (Exception)
        {
            // A failed write of the recovery copy must not break editing; the next change tries again.
        }
    }

    // What is still waiting is written now: closing the window within the delay of the last edit must not lose it.
    public void Dispose()
    {
        Library? pending;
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
            // On another thread: the write must not wait for the caller's, which is blocked here.
            Task.Run(() => write(pending)).GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            // Closing must not fail because the copy could not be written.
        }
    }
}
