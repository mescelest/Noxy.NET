using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Shared.UI.Fluxor.Abstractions;

public abstract class BaseComponentPageFluxor : BaseComponentBlazorFluxor, IPageComponent
{
    protected const string FullscreenPageClass = UISharedConstants.ClassPageFullscreen;

    public override string CssClass => ComponentMetadata.CombineCssClass(base.CssClass, UISharedConstants.ClassPage);
}
