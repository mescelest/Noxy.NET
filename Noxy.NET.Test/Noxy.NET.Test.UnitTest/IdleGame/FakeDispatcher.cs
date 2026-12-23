using Fluxor;

namespace Noxy.NET.Test.IdleGame;

public sealed class FakeDispatcher : IDispatcher
{
    public List<object> DispatchedList { get; } = [];

    public event EventHandler<ActionDispatchedEventArgs>? ActionDispatched;

    public void Dispatch(object action)
    {
        DispatchedList.Add(action);
        ActionDispatched?.Invoke(this, new(action));
    }
}
