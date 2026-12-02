using Fluxor;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

// A Fluxor state that holds whatever value the test sets.
public sealed class FakeState<T> : IState<T>
{
    public FakeState(T value)
    {
        Value = value;
    }

    public T Value { get; set; }

    public event EventHandler? StateChanged;

    public void Raise()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
