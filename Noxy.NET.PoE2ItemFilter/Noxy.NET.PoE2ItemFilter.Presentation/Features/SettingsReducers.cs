using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Models;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

public static class SettingsReducers
{
    public record SetSettingsAction(AppSettings Settings);
    public record ExportSettingsAction;
    public record ImportSettingsAction;

    [ReducerMethod]
    public static SettingsState ReduceSetSettings(SettingsState state, SetSettingsAction action) => state with { Settings = action.Settings };
}
