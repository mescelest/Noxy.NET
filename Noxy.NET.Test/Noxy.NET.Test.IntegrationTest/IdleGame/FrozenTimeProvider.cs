namespace Noxy.NET.Test.IdleGame;

// Stands still until a test moves it. It starts at the real time, so the tokens it dates are valid to the bearer validation, which reads the system clock.
public class FrozenTimeProvider : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public void Advance(TimeSpan time) => _now += time;

    public override DateTimeOffset GetUtcNow() => _now;
}
