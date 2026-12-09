using Microsoft.AspNetCore.Components;

namespace Noxy.NET.Shared.UI.Interfaces;

public interface INotifyInputChanged
{
    public EventCallback<ChangeEventArgs> OnChange { get; set; }
}
