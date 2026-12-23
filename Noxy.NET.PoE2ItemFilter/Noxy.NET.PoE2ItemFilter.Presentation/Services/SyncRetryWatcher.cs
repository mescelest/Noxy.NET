using Fluxor;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Services;

// Tries again for what did not reach the server, for as long as the app runs.
public sealed class SyncRetryWatcher(TimeProvider time, IDispatcher dispatcher) : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    private ITimer? _timer;

    public void Start()
    {
        _timer ??= time.CreateTimer(_ => dispatcher.Dispatch(new SyncRetryAction()), null, Interval, Interval);
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
