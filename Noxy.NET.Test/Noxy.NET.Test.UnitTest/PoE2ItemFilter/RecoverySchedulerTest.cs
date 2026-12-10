using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class RecoverySchedulerTest
{
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _time = new();
    private readonly List<Filter> _writtenList = [];

    private RecoveryScheduler Make(Func<Filter, Task>? write = null) => new(write ?? (filter =>
    {
        _writtenList.Add(filter);
        return Task.CompletedTask;
    }), Delay, _time);

    [Fact]
    public void Notify_AfterTheDelay_WritesOnceWithThatFilter()
    {
        using RecoveryScheduler scheduler = Make();
        Filter filter = new() { Name = "A" };

        scheduler.Notify(filter);
        _time.Advance(Delay - TimeSpan.FromMilliseconds(1));
        Assert.Empty(_writtenList);
        _time.Advance(TimeSpan.FromMilliseconds(1));

        Assert.Same(filter, Assert.Single(_writtenList));
    }

    [Fact]
    public void Notify_ThreeTimesWithinTheDelay_WritesOnlyTheLast()
    {
        using RecoveryScheduler scheduler = Make();
        Filter last = new() { Name = "C" };

        scheduler.Notify(new() { Name = "A" });
        _time.Advance(TimeSpan.FromMilliseconds(400));
        scheduler.Notify(new() { Name = "B" });
        _time.Advance(TimeSpan.FromMilliseconds(400));
        scheduler.Notify(last);
        _time.Advance(TimeSpan.FromMilliseconds(900));
        Assert.Empty(_writtenList);
        _time.Advance(TimeSpan.FromMilliseconds(200));

        Assert.Same(last, Assert.Single(_writtenList));
    }

    [Fact]
    public void Notify_WriteThrows_NothingThrowsOutOfTheTimer_AndTheNextNotifyStillWrites()
    {
        int calls = 0;
        using RecoveryScheduler scheduler = Make(_ =>
        {
            calls++;
            throw new IOException("disk full");
        });

        scheduler.Notify(new());
        _time.Advance(Delay);
        scheduler.Notify(new());
        _time.Advance(Delay);

        Assert.Equal(2, calls);
    }

    [Fact]
    public void Dispose_WritesAPendingFilterAtOnce_AndLaterNotifiesDoNothing()
    {
        RecoveryScheduler scheduler = Make();
        Filter pending = new() { Name = "Pending" };
        scheduler.Notify(pending);

        scheduler.Dispose();
        scheduler.Notify(new());
        _time.Advance(Delay * 2);

        Assert.Same(pending, Assert.Single(_writtenList));
    }

    [Fact]
    public void Dispose_NothingPending_WritesNothing()
    {
        RecoveryScheduler scheduler = Make();
        scheduler.Notify(new());
        _time.Advance(Delay);
        _writtenList.Clear();

        scheduler.Dispose();

        Assert.Empty(_writtenList);
    }
}
