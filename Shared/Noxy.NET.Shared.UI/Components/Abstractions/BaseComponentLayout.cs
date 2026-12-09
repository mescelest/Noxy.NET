using Microsoft.AspNetCore.Components;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Shared.UI.Components.Abstractions;

public abstract class BaseComponentLayout : LayoutComponentBase, ILayoutComponent
{
    public ComponentMetadata Metadata { get; }

    public string CssClass => Metadata.Name;

    protected BaseComponentLayout()
    {
        Metadata = new(GetType());
    }
}
