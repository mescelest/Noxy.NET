using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class RecoverySchedulerCloseTest
{
    // As a UI thread that is blocked: what is posted to it never runs.
    private sealed class BlockedContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) { }
    }

    [Fact]
    public void Dispose_FinishesAWriteThatWaits_WhileTheCallerIsBlocked()
    {
        bool isWritten = false;
        RecoveryScheduler scheduler = new(async _ =>
        {
            await Task.Delay(20);
            isWritten = true;
        }, TimeSpan.FromMinutes(1), TimeProvider.System);
        scheduler.Notify(new Library());

        Thread thread = new(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new BlockedContext());
            scheduler.Dispose();
        }) { IsBackground = true };
        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(5)));
        Assert.True(isWritten);
    }
}
