using Fluxor;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

public sealed class FakeState<T>(T value) : IState<T>
{
    public T Value { get; private set; } = value;

    public event EventHandler? StateChanged;

    public void Set(T value)
    {
        Value = value;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
