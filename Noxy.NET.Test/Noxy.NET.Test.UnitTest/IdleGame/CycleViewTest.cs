using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Presentation;

namespace Noxy.NET.Test.IdleGame;

public class CycleViewTest
{
    private readonly CycleView _cycle = new(10, 5, 1);

    [Fact]
    public void Progress_CountsWhatTheServerSaid_AndTheTimeSince()
    {
        Assert.Equal(0.5, _cycle.Progress(TimeSpan.Zero));
        Assert.Equal(0.8, _cycle.Progress(TimeSpan.FromSeconds(3)));
    }

    [Fact]
    public void Progress_StopsAtOne() => Assert.Equal(1, _cycle.Progress(TimeSpan.FromHours(1)));

    [Fact]
    public void IsDue_OnceTheCycleHasRunOut()
    {
        Assert.False(_cycle.IsDue(TimeSpan.FromSeconds(4)));
        Assert.True(_cycle.IsDue(TimeSpan.FromSeconds(5)));
    }
}
