using Fluxor;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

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
