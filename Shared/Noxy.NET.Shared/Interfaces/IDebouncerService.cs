using Noxy.NET.Shared.Services;

namespace Noxy.NET.Shared.Interfaces;

public interface IDebouncerService
{
    void Debounce(Action callback, DebounceOptions? options = null);
    void Debounce(Func<Task> callback, DebounceOptions? options = null);
}
