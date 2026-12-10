using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

public sealed record SettingsState(AppSettings Settings);

// Starts with what is stored, which an attribute on the state cannot say.
public class SettingsFeature(ISettingsStore store) : Feature<SettingsState>
{
    public override string GetName() => nameof(SettingsState);

    protected override SettingsState GetInitialState() => new(store.Read());
}
