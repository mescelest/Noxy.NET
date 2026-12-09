using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Shared.UI.Interfaces;

public interface IBlazorComponent
{
    ComponentMetadata Metadata { get; }

    Guid UUID { get; }
    string UUIDString { get; }
    string UUIDCode { get; }
    string CssClass { get; }
    bool IsRendered { get; }
}
