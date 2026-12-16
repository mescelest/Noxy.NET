using Fluxor.Blazor.Web.Components;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Shared.UI.Fluxor.Abstractions;

public abstract class BaseComponentLayoutFluxor : FluxorLayout, ILayoutComponent
{
    public ComponentMetadata Metadata { get; }

    public string CssClass => Metadata.Name;

    protected BaseComponentLayoutFluxor()
    {
        Metadata = new(GetType());
    }
}
