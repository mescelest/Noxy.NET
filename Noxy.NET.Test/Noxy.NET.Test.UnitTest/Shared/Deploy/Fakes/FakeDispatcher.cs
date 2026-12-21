using Fluxor;

namespace Noxy.NET.Test.Shared.Deploy.Fakes;

public sealed class FakeDispatcher : IDispatcher
{
    public List<object> DispatchedList { get; } = [];

    public event EventHandler<ActionDispatchedEventArgs>? ActionDispatched;

    public void Dispatch(object action)
    {
        lock (DispatchedList) DispatchedList.Add(action);
        ActionDispatched?.Invoke(this, new(action));
    }
}
