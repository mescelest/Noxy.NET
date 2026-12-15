using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class RecoverySchedulerTest
{
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _time = new();
    private readonly List<Library> _writtenList = [];

    // Libraries are told apart by the name of their one filter.
    private static Library LibraryNamed(string name) => new Library().WithFilter(new Filter { Name = name });

    private RecoveryScheduler Make(Func<Library, Task>? write = null) => new(write ?? (library =>
    {
        _writtenList.Add(library);
        return Task.CompletedTask;
    }), Delay, _time);

    [Fact]
    public void Notify_AfterTheDelay_WritesOnceWithThatLibrary()
    {
        using RecoveryScheduler scheduler = Make();
        Library filter = LibraryNamed("A");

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
        Library last = LibraryNamed("C");

        scheduler.Notify(LibraryNamed("A"));
        _time.Advance(TimeSpan.FromMilliseconds(400));
        scheduler.Notify(LibraryNamed("B"));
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
    public void Dispose_WritesAPendingLibraryAtOnce_AndLaterNotifiesDoNothing()
    {
        RecoveryScheduler scheduler = Make();
        Library pending = LibraryNamed("Pending");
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
