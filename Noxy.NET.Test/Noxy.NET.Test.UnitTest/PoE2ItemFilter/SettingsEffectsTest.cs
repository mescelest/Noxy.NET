using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.Shared.UI.Enums;
using Noxy.NET.Shared.UI.Models;
using Noxy.NET.Shared.UI.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public sealed class SettingsEffectsTest : IDisposable
{
    private readonly FakeSettingsStore _store = new();
    private readonly FakeFilterStore _filterStore = new();
    private readonly FakeFileDialogs _dialogs = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly ToastService _toasts = new(TimeProvider.System);
    private readonly FakeState<SettingsState> _state = new(new(new() { FolderGame = "C:\\Game" }));
    private readonly SettingsEffects _effects;

    public SettingsEffectsTest()
    {
        _effects = new(_store, _filterStore, _dialogs, _toasts, _state);
    }

    public void Dispose() => _toasts.Dispose();

    [Fact]
    public void TheState_StartsWithWhatIsStored()
    {
        _store.Stored = new() { FolderGame = "D:\\Stored" };

        Assert.Equal("D:\\Stored", new SettingsFeature(_store).State.Settings.FolderGame);
    }

    [Fact]
    public void SettingSettings_ChangesTheState()
    {
        AppSettings settings = new() { FolderGame = "D:\\New" };

        Assert.Equal(settings, SettingsReducers.ReduceSetSettings(_state.Value, new(settings)).Settings);
    }

    [Fact]
    public async Task SettingSettings_SavesThemAtOnce()
    {
        AppSettings settings = new() { FolderGame = "D:\\New" };

        await _effects.HandleSetSettingsAction(new(settings), _dispatcher);

        Assert.Equal(settings, _store.Stored);
    }

    [Fact]
    public async Task SettingSettings_ThatCannotBeSaved_SaysSo()
    {
        _store.ThrowOnWrite = true;

        await _effects.HandleSetSettingsAction(new(_state.Value.Settings), _dispatcher);

        Assert.Equal(StatusEnum.Error, Assert.Single(_toasts.GetVisibleList()).Status);
    }

    [Fact]
    public async Task Export_WritesTheSettings_StartingInTheExportFolder()
    {
        await _effects.HandleExportSettingsAction(new(), _dispatcher);

        (string name, string extension, string content) = Assert.Single(_dialogs.SavedList);
        Assert.Equal("magpie-settings", name);
        Assert.Equal("json", extension);
        Assert.Equal(_store.Serialize(_state.Value.Settings), content);
        Assert.Equal(_state.Value.Settings.FolderExport, Assert.Single(_dialogs.FolderList));
        Assert.Equal(_state.Value.Settings.FolderExport, Assert.Single(_filterStore.PreparedList));
    }

    [Fact]
    public async Task Import_SetsTheSettingsOfTheFile()
    {
        AppSettings imported = new() { FolderGame = "D:\\Theirs" };
        _dialogs.TextToOpen = _store.Serialize(imported);

        await _effects.HandleImportSettingsAction(new(), _dispatcher);

        Assert.Equal(imported, Assert.IsType<SettingsReducers.SetSettingsAction>(Assert.Single(_dispatcher.DispatchedList)).Settings);
        Assert.Equal("Settings imported.", Assert.Single(_toasts.GetVisibleList()).Message);
    }

    [Fact]
    public async Task Import_WithAFolderThatIsNotHere_SaysItWasSkipped()
    {
        _store.ExistingFolderPredicate = _ => false;
        _dialogs.TextToOpen = _store.Serialize(new() { FolderGame = "D:\\Theirs" });

        await _effects.HandleImportSettingsAction(new(), _dispatcher);

        Toast toast = Assert.Single(_toasts.GetVisibleList());
        Assert.Equal("Settings imported. Not found on this PC, so not changed: Path of Exile 2 folder.", toast.Message);
        Assert.Equal(StatusEnum.Warning, toast.Status);
    }

    [Fact]
    public async Task Import_OfSomethingElse_ChangesNothing_AndSaysSo()
    {
        _dialogs.TextToOpen = "not json";

        await _effects.HandleImportSettingsAction(new(), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList);
        Assert.Equal("That is not a Magpie settings file.", Assert.Single(_toasts.GetVisibleList()).Message);
    }

    [Fact]
    public async Task Import_Cancelled_DoesNothing()
    {
        await _effects.HandleImportSettingsAction(new(), _dispatcher);

        Assert.Empty(_dispatcher.DispatchedList);
        Assert.Empty(_toasts.GetVisibleList());
    }
}
