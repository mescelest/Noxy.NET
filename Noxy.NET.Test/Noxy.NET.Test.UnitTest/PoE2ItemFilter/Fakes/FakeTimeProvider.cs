namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// Time only moves when a test says so: Advance runs the timers that have come due.
public sealed class FakeTimeProvider : TimeProvider
{
    private readonly List<FakeTimer> _timerList = [];
    private TimeSpan _now = TimeSpan.Zero;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        FakeTimer timer = new(callback, state, _now + dueTime);
        _timerList.Add(timer);

        return timer;
    }

    public void Advance(TimeSpan span)
    {
        _now += span;
        foreach (FakeTimer timer in _timerList.ToList())
        {
            if (!timer.IsDisposed && !timer.HasFired && timer.Due <= _now)
            {
                timer.Fire();
            }
        }
    }

    private sealed class FakeTimer(TimerCallback callback, object? state, TimeSpan due) : ITimer
    {
        public TimeSpan Due { get; } = due;

        public bool IsDisposed { get; private set; }

        public bool HasFired { get; private set; }

        public void Fire()
        {
            HasFired = true;
            callback(state);
        }

        public bool Change(TimeSpan dueTime, TimeSpan period) => false;

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;

            return ValueTask.CompletedTask;
        }
    }
}
