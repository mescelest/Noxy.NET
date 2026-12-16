using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.UI.Models;

namespace Noxy.NET.Shared.UI.Fluxor.Abstractions;

public abstract class BaseComponentElementFluxor : BaseComponentBlazorFluxor, IElementComponent
{
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; init; }

    public override string CssClass => ComponentMetadata.CombineCssClass(base.CssClass, GetComponentClass());

    public virtual string GetComponentClass()
    {
        return ComponentMetadata.ExtractCssClass(AdditionalAttributes);
    }

    public bool TryExtractAttribute<T>(string attribute, [NotNullWhen(true)] out T? result)
    {
        return ComponentMetadata.TryExtractAttribute(AdditionalAttributes, attribute, out result);
    }
}
