using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Shared.UI.Interfaces;

public interface ILayoutComponent
{
    ComponentMetadata Metadata { get; }

    string CssClass { get; }
}
