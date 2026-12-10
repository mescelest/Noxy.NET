namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeTimer(FakeTimeProvider provider, TimerCallback callback, object? state, DateTimeOffset due, TimeSpan period) : ITimer
{
    private TimeSpan _period = period;

    public DateTimeOffset Due { get; private set; } = due;
    public bool IsActive { get; private set; } = true;

    public bool Change(TimeSpan dueTime, TimeSpan period)
    {
        _period = period;
        Due = provider.Now + dueTime;
        IsActive = dueTime != Timeout.InfiniteTimeSpan;
        return true;
    }

    public void Fire()
    {
        IsActive = _period > TimeSpan.Zero;
        if (IsActive) Due += _period;

        callback(state);
    }

    public void Dispose()
    {
        IsActive = false;
        provider.Remove(this);
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
