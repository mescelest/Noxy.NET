using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer;

public class AppVisibilityTest
{
    private static readonly TimeSpan Period = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _time = new();
    private int _tickCount;

    private Task Tick()
    {
        Interlocked.Increment(ref _tickCount);
        return Task.CompletedTask;
    }

    private static async Task Until(Func<bool> condition)
    {
        for (int i = 0; i < 500 && !condition(); i++) await Task.Delay(2, TestContext.Current.CancellationToken);

        Assert.True(condition());
    }

    private async Task Advance(int expectedTickCount)
    {
        await Until(() => _time.ActiveTimerCount == 1);
        _time.Advance(Period);
        await Until(() => _tickCount == expectedTickCount);
    }

    [Fact]
    public async Task TickWhileVisible_Visible_TicksEveryPeriod()
    {
        AppVisibility visibility = new(_time);
        using CancellationTokenSource source = new();

        _ = visibility.TickWhileVisible(Period, Tick, source.Token);

        Assert.Equal(0, _tickCount);
        await Advance(1);
        await Advance(2);
        await source.CancelAsync();
    }

    [Fact]
    public async Task TickWhileVisible_Hidden_RunsNoTimer()
    {
        AppVisibility visibility = new(_time);
        using CancellationTokenSource source = new();
        _ = visibility.TickWhileVisible(Period, Tick, source.Token);
        await Advance(1);

        visibility.Hide();

        await Until(() => _time.ActiveTimerCount == 0);
        _time.Advance(Period * 10);
        Assert.Equal(1, _tickCount);
        await source.CancelAsync();
    }

    [Fact]
    public async Task TickWhileVisible_ShownAgain_TicksAtOnceAndGoesOn()
    {
        AppVisibility visibility = new(_time);
        using CancellationTokenSource source = new();
        _ = visibility.TickWhileVisible(Period, Tick, source.Token);
        await Advance(1);
        visibility.Hide();
        await Until(() => _time.ActiveTimerCount == 0);

        visibility.Show();

        await Until(() => _tickCount == 2);
        await Advance(3);
        await source.CancelAsync();
    }

    [Fact]
    public async Task TickWhileVisible_StartedHidden_WaitsUntilShown()
    {
        AppVisibility visibility = new(_time);
        visibility.Hide();
        using CancellationTokenSource source = new();

        _ = visibility.TickWhileVisible(Period, Tick, source.Token);

        Assert.Equal(0, _time.ActiveTimerCount);
        Assert.Equal(0, _tickCount);
        visibility.Show();
        await Until(() => _tickCount == 1);
        await source.CancelAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TickWhileVisible_Cancelled_Ends(bool isHidden)
    {
        AppVisibility visibility = new(_time);
        if (isHidden) visibility.Hide();
        using CancellationTokenSource source = new();
        Task task = visibility.TickWhileVisible(Period, Tick, source.Token);

        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(0, _time.ActiveTimerCount);
    }

    [Fact]
    public void Show_AfterHide_RaisesShownOnce()
    {
        AppVisibility visibility = new(_time);
        int shownCount = 0;
        visibility.Shown += () => shownCount++;

        visibility.Show();
        visibility.Hide();
        Assert.False(visibility.IsVisible);
        visibility.Show();
        visibility.Show();

        Assert.True(visibility.IsVisible);
        Assert.Equal(1, shownCount);
    }
}
