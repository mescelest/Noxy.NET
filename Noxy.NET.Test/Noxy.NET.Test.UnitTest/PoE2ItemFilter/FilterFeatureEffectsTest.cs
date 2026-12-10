using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class FilterFeatureEffectsTest
{
    private readonly FakeFileDialogs _dialogs = new();
    private readonly FakeFilterStore _store = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FakeState<FilterFeatureState> _state = new(new());
    private readonly FilterFeatureEffects _effects;

    public FilterFeatureEffectsTest()
    {
        _effects = new(new FilterCompilerService(), _store, _dialogs, _state, _dispatcher);
    }

    private void SetName(string name) => _state.Set(_state.Value with { Filter = _state.Value.Filter with { Name = name } });

    [Fact]
    public async Task ExportFilter_Saved_WritesJsonUnderTheFilterName_AndDeletesTheRecoveryCopy()
    {
        await _effects.HandleExportFilterAction(new(), _dispatcher);

        (string name, string extension, string content) = Assert.Single(_dialogs.SavedList);
        Assert.Equal("MyFilter", name);
        Assert.Equal("json", extension);
        Assert.Equal(_store.SerializeFilter(_state.Value.Filter), content);
        Assert.Equal(1, _store.DeleteCount);
        Assert.IsType<FilterFeatureReducers.ExportFilterSuccessAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Fact]
    public async Task ExportFilter_SavingThrows_EndsLoading_AndKeepsTheRecoveryCopy()
    {
        _dialogs.ThrowOnSave = true;

        await _effects.HandleExportFilterAction(new(), _dispatcher);

        Assert.Equal(0, _store.DeleteCount);
        Assert.IsType<FilterFeatureReducers.LoadFailedAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Fact]
    public async Task ExportFilter_Cancelled_KeepsTheRecoveryCopy_AndOnlyEndsLoading()
    {
        _dialogs.SaveResult = false;

        await _effects.HandleExportFilterAction(new(), _dispatcher);

        Assert.Equal(0, _store.DeleteCount);
        Assert.IsType<FilterFeatureReducers.ExportFilterSuccessAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Fact]
    public async Task ExportFilter_NameWithForbiddenCharacters_IsSanitized()
    {
        SetName("a:b*c");

        await _effects.HandleExportFilterAction(new(), _dispatcher);

        string name = Assert.Single(_dialogs.SavedList).Name;
        Assert.DoesNotContain(':', name);
        Assert.DoesNotContain('*', name);
    }

    [Fact]
    public async Task ExportFilter_BlankName_UsesTheDefaultName()
    {
        SetName("  ");

        await _effects.HandleExportFilterAction(new(), _dispatcher);

        Assert.Equal("filter", Assert.Single(_dialogs.SavedList).Name);
    }

    [Fact]
    public async Task SaveFilter_WritesTheCompiledFilter_AndNeverTouchesRecovery()
    {
        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        (string name, string extension, string content) = Assert.Single(_dialogs.SavedList);
        Assert.Equal("MyFilter", name);
        Assert.Equal("filter", extension);
        Assert.Equal(new FilterCompilerService().Compile(_state.Value.Filter), content);
        Assert.Equal(0, _store.DeleteCount);
    }

    [Fact]
    public async Task ExportGroup_WritesTheGroupUnderFilterAndGroupName()
    {
        Guid id = _state.Value.Filter.GroupList[0].ID;

        await _effects.HandleExportGroupAction(new(id), _dispatcher);

        (string name, string extension, _) = Assert.Single(_dialogs.SavedList);
        Assert.Equal("MyFilter.Newgroup", name); // SanitizeFileName takes the space out
        Assert.Equal("json", extension);
    }

    [Fact]
    public async Task ExportGroup_UnknownGroup_ExportsTheDefaultGroup_BecauseTheDefaultCheckNeverMatches()
    {
        await _effects.HandleExportGroupAction(new(Guid.NewGuid()), _dispatcher);

        // Today's behaviour, probably not meant: FilterGroup.Default is a new group with a new ID on every call, so the "no such group" check in the effect never matches. Listed in the ledger, not changed in this restructure.
        Assert.Single(_dialogs.SavedList);
        Assert.IsType<FilterFeatureReducers.ExportGroupSuccessAction>(Assert.Single(_dispatcher.DispatchedList));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    public async Task ImportFilter_NothingUsable_KeepsTheOpenFilter_AndDoesNotThrow(string? text)
    {
        _dialogs.TextToOpen = text;

        await _effects.HandleImportFilterAction(new(), _dispatcher);

        Assert.Same(_state.Value.Filter, Assert.IsType<FilterFeatureReducers.ImportFilterSuccessAction>(Assert.Single(_dispatcher.DispatchedList)).RootFilter);
    }

    [Fact]
    public async Task ImportFilter_ValidJson_DispatchesTheImportedFilter()
    {
        _dialogs.TextToOpen = _store.SerializeFilter(new() { Name = "Imported" });

        await _effects.HandleImportFilterAction(new(), _dispatcher);

        Assert.Equal("Imported", Assert.IsType<FilterFeatureReducers.ImportFilterSuccessAction>(Assert.Single(_dispatcher.DispatchedList)).RootFilter.Name);
    }

    [Fact]
    public async Task ImportGroup_ValidJson_MergesTheGroup_ThenEndsLoading()
    {
        FilterGroupExport package = new(FilterGroup.Default with { Name = "In" }, []);
        _dialogs.TextToOpen = _store.SerializeGroup(package);

        await _effects.HandleImportGroupAction(new(), _dispatcher);

        Assert.Equal("In", Assert.IsType<FilterFeatureReducers.MergeGroupAndColorsAction>(_dispatcher.DispatchedList[0]).Group.Name);
        Assert.IsType<FilterFeatureReducers.ImportGroupSuccessAction>(_dispatcher.DispatchedList[1]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("not json")]
    public async Task ImportGroup_NothingUsable_MergesNothing(string? text)
    {
        _dialogs.TextToOpen = text;

        await _effects.HandleImportGroupAction(new(), _dispatcher);

        Assert.IsType<FilterFeatureReducers.ImportGroupSuccessAction>(Assert.Single(_dispatcher.DispatchedList));
    }
}
