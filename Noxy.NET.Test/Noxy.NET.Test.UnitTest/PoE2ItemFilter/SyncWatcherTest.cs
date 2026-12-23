using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;
using Noxy.NET.Shared.UI.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

// What watches the sync for as long as the app runs.
public class SyncWatcherTest
{
    private readonly FakeDispatcher _dispatcher = new();

    [Fact]
    public void TheRetryWatcher_DispatchesOnceAMinute()
    {
        FakeTimeProvider time = new();
        using SyncRetryWatcher watcher = new(time, _dispatcher);
        watcher.Start();

        time.Advance(TimeSpan.FromSeconds(59));
        Assert.Empty(_dispatcher.DispatchedList);

        time.Advance(TimeSpan.FromSeconds(1));
        time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(2, _dispatcher.DispatchedList.OfType<SyncRetryAction>().Count());
    }

    [Fact]
    public void TheSameProblemTwice_ShowsOneToast()
    {
        FakeAccountSession sync = new(new());
        using ToastService toasts = new(TimeProvider.System);
        using SyncReportWatcher watcher = new(sync, _dispatcher, toasts);
        watcher.Start();

        sync.Report("Down");
        Guid first = Assert.Single(toasts.GetVisibleList()).ID;
        sync.Report("Down");

        Assert.Equal(first, Assert.Single(toasts.GetVisibleList()).ID);
        Assert.Equal(2, _dispatcher.DispatchedList.OfType<SyncReportedAction>().Count());
    }

    [Fact]
    public void Conflicts_ReachTheState()
    {
        FakeAccountSession sync = new(new());
        using ToastService toasts = new(TimeProvider.System);
        using SyncReportWatcher watcher = new(sync, _dispatcher, toasts);
        watcher.Start();

        sync.Find([]);

        Assert.IsType<SyncConflictsFoundAction>(Assert.Single(_dispatcher.DispatchedList));
    }
}
