using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

public class SettingsEffects(ISettingsStore store, IFilterStore filterStore, IFileDialogs dialogs, IToastService toasts, IState<SettingsState> state)
{
    private const string NameExport = "magpie-settings";
    private const string JsonExtension = "json";
    private static string TitleImport => PresentationTexts.ImportSettings;

    // Every change is saved at once: there is no Save button to forget.
    [EffectMethod]
    public Task HandleSetSettingsAction(SettingsReducers.SetSettingsAction action, IDispatcher dispatcher)
    {
        return RunSafe(PresentationTexts.TheSettingsCouldNotBeSaved, () => store.Write(action.Settings));
    }

    [EffectMethod]
    public Task HandleExportSettingsAction(SettingsReducers.ExportSettingsAction action, IDispatcher dispatcher)
    {
        return RunSafe(PresentationTexts.TheSettingsCouldNotBeExported, async () =>
        {
            AppSettings settings = state.Value.Settings;
            filterStore.PrepareFolder(settings.FolderExport);
            await dialogs.SaveText(NameExport, JsonExtension, store.Serialize(settings), settings.FolderExport);
        });
    }

    [EffectMethod]
    public Task HandleImportSettingsAction(SettingsReducers.ImportSettingsAction action, IDispatcher dispatcher)
    {
        return RunSafe(PresentationTexts.TheSettingsCouldNotBeImported, async () =>
        {
            string? text = await dialogs.OpenText(TitleImport, JsonExtension, state.Value.Settings.FolderExport);
            if (text is null) return;

            if (store.Deserialize(text) is not { } imported)
            {
                toasts.ShowError(PresentationTexts.ThatIsNotAMagpieSettings);
                return;
            }

            AppSettingsImport result = state.Value.Settings.Import(imported, store.FolderExists);
            dispatcher.Dispatch(new SettingsReducers.SetSettingsAction(result.Settings));

            if (result.SkippedList.Count == 0) toasts.ShowSuccess(PresentationTexts.SettingsImported);
            else toasts.ShowWarning(string.Format(PresentationTexts.SettingsImportedNotFoundOnThis, string.Join(", ", result.SkippedList)));
        });
    }

    private async Task RunSafe(string failure, Func<Task> process)
    {
        try
        {
            await process();
        }
        catch (Exception e)
        {
            toasts.ShowError($"{failure}: {e.Message}");
        }
    }
}
