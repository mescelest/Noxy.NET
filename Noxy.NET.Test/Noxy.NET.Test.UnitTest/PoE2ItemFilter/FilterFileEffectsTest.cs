using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Files;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.Shared.UI.Enums;
using Noxy.NET.Shared.UI.Models;
using Noxy.NET.Shared.UI.Services;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class FilterFileEffectsTest : IDisposable
{
    public void Dispose() => _toasts.Dispose();

    private readonly FakeFileDialogs _dialogs = new();
    private readonly FakeFilterStore _store = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FakeState<LibraryState> _state = new(new());
    private readonly ToastService _toasts = new(TimeProvider.System);
    private readonly FakeState<SettingsState> _settings = new(new(new() { FolderGame = "C:\\Game" }));
    private readonly FilterFileEffects _effects;

    public FilterFileEffectsTest()
    {
        _effects = new(new FilterCompilerService(), _store, _dialogs, _toasts, _state, _settings, _dispatcher);
    }

    private Library Library => _state.Value.Library;
    private Guid FilterID => _state.Value.OpenFilterID!.Value;

    private string Compiled => new FilterCompilerService().Compile(Library, FilterID).Text;

    private string ExportOfFilter => _store.SerializeExport(Library.ClosureOf(LibraryItemKindEnum.Filter, FilterID).Export);

    private ResolvedGroup FirstGroup => Library.ResolveFilter(FilterID)!.GroupList[0];

    // The open filter has one group of these blocks, and the library has nothing else.
    private void SetBlocks(params BaseType[][] baseTypeListByBlock)
    {
        List<FilterBlock> blockList = [.. baseTypeListByBlock.Select(x => FilterBlock.Default with { BaseTypeList = [.. x] })];
        SetGroupsOf(blockList, "New group");
    }

    private List<Guid> SetGroupsOf(List<FilterBlock> blockList, params string[] nameList)
    {
        List<LibraryGroup> groupList = [.. nameList.Select(x => new LibraryGroup { Name = x, BlockIDList = [.. blockList.Select(b => b.ID)] })];
        Library library = new Library().WithFilter(new Filter { Name = "MyFilter", GroupRefList = [.. groupList.Select(g => new FilterGroupRef { GroupID = g.ID })] });
        foreach (FilterBlock block in blockList) library = library.WithBlock(block);
        foreach (LibraryGroup group in groupList) library = library.WithGroup(group);

        _state.Set(new LibraryState().WithLibrary(library) with { OpenFilterID = library.FilterList[0].ID });

        return [.. groupList.Select(x => x.ID)];
    }

    // What the operation asked of the filter, without the word that it is done, which every operation ends with.
    private List<object> Edits()
    {
        Assert.IsType<FilterFileFinishedAction>(_dispatcher.DispatchedList[^1]);
        Assert.Single(_dispatcher.DispatchedList.OfType<FilterFileFinishedAction>());

        return _dispatcher.DispatchedList[..^1];
    }

    private void AssertError(string message)
    {
        Toast toast = Assert.Single(_toasts.GetVisibleList());
        Assert.Equal(message, toast.Message);
        Assert.Equal(StatusEnum.Error, toast.Status);
    }

    private Toast WarningToast => Assert.Single(_toasts.GetVisibleList(), x => x.Status == StatusEnum.Warning);

    [Fact]
    public async Task SaveFilter_WithOutdatedItems_WarnsWhatWasLeftOut()
    {
        SetBlocks([SampleGameData.Warden, SampleGameData.Old], [SampleGameData.Relic]);

        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        Assert.Equal("Left out of the compiled filter: 2 items, 1 block.", WarningToast.Message);
    }

    [Fact]
    public async Task SaveFilter_WithoutASkippedBlock_DoesNotMentionBlocks()
    {
        SetBlocks([SampleGameData.Warden, SampleGameData.Old]);

        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        Assert.Equal("Left out of the compiled filter: 1 item.", WarningToast.Message);
    }

    [Fact]
    public async Task SaveFilter_WritesIntoTheGameFolder_WithoutADialog_AndSaysSo()
    {
        SetBlocks([SampleGameData.Warden]);

        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        (string folder, string name, string text) = Assert.Single(_store.CompiledList);
        Assert.Equal("C:\\Game", folder);
        Assert.Equal("MyFilter", name);
        Assert.Equal(Compiled, text);
        Assert.Empty(_dialogs.SavedList);
        Toast toast = Assert.Single(_toasts.GetVisibleList());
        Assert.Equal("Saved MyFilter.filter to the Path of Exile 2 folder.", toast.Message);
        Assert.Equal(StatusEnum.Success, toast.Status);
        Assert.Equal(0, _store.DeleteCount);
        Assert.Empty(Edits());
    }

    [Fact]
    public async Task SaveFilter_WithExportOnSave_AlsoWritesTheJsonIntoTheExportFolder()
    {
        _settings.Set(new(_settings.Value.Settings with { IsExportingOnSave = true }));

        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        (string folder, string name, string json) = Assert.Single(_store.ExportList);
        Assert.Equal(_settings.Value.Settings.FolderExport, folder);
        Assert.Equal("MyFilter", name);
        Assert.Equal(ExportOfFilter, json);
        Assert.Empty(_dialogs.SavedList);
        Assert.Equal(1, _store.DeleteCount); // the file holds what is open, so the recovery copy is not needed
    }

    [Fact]
    public async Task SaveFilter_WithoutExportOnSave_WritesNoJson()
    {
        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        Assert.Empty(_store.ExportList);
    }

    // Nothing was written, so nothing was left out of anything.
    [Fact]
    public async Task SaveFilter_WithoutTheGameFolder_OnlySaysToChooseIt()
    {
        _store.GameFolderExists = false;
        SetBlocks([SampleGameData.Old]);

        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        Toast toast = Assert.Single(_toasts.GetVisibleList());
        Assert.Equal("The Path of Exile 2 folder does not exist. Choose it under Settings.", toast.Message);
        Assert.Equal(StatusEnum.Error, toast.Status);
    }

    [Fact]
    public async Task SaveFilter_ThatCannotBeWritten_SaysSo()
    {
        _store.ThrowOnWriteCompiled = true;

        await _effects.HandleSaveFilterAction(new(), _dispatcher);

        AssertError("The filter could not be saved: file is locked");
        Assert.Empty(Edits());
    }

    [Fact]
    public async Task EveryExportAndImport_OpensInTheExportFolder()
    {
        ResolvedGroup group = FirstGroup;

        await _effects.HandleExportFilterAction(new(), _dispatcher);
        await _effects.HandleExportGroupAction(new(group.ID), _dispatcher);
        await _effects.HandleImportFilterAction(new(), _dispatcher);
        await _effects.HandleImportGroupsAction(new(), _dispatcher);
        await _effects.HandleImportBlockAction(new(group.ID), _dispatcher);

        Assert.Equal(5, _dialogs.FolderList.Count);
        Assert.All(_dialogs.FolderList, x => Assert.Equal(_settings.Value.Settings.FolderExport, x));
        Assert.Equal(2, _store.PreparedList.Count); // only an export makes the folder
    }

    [Fact]
    public async Task ExportBlock_WritesTheBlockWithTheColorsItUses()
    {
        FilterColor color = Library.GetColorList(FilterColorTypeEnum.Text)[0];
        FilterBlock block = FilterBlock.Default.WithColor(FilterKeywordEnum.SetTextColor, color) with { Name = "Boss drops" };
        _state.Set(_state.Value.WithLibrary(Library.WithBlock(block)));

        await _effects.HandleExportBlockAction(new(block.ID), _dispatcher);

        (string name, string extension, string content) = Assert.Single(_dialogs.SavedList);
        Assert.Equal("MyFilter.Bossdrops", name);
        Assert.Equal("json", extension);
        LibraryExport read = _store.ReadFilterFile(content)!;
        Assert.Equal("Boss drops", Assert.Single(read.BlockList).Name);
        Assert.Equal(color.ID, Assert.Single(read.ColorList).Color.ID);
    }

    // A group or a block export lies in the same folder and is JSON too; read as a filter it would be an empty one.
    [Theory]
    [InlineData("""{"$id":"1","Group":{},"ColorList":[]}""")]
    [InlineData("""{"$id":"1","Block":{},"ColorList":[]}""")]
    [InlineData("{}")]
    public async Task ImportFilter_NotAFilter_LeavesTheFilterAlone_AndSaysSo(string text)
    {
        _dialogs.TextToOpen = text;

        await _effects.HandleImportFilterAction(new(), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The filter could not be imported: the file is not a filter.");
    }

    [Fact]
    public async Task ImportBlock_AddsItToTheGroup()
    {
        Guid groupID = FirstGroup.ID;
        _dialogs.TextToOpen = _store.SerializeExport(new() { BlockList = [FilterBlock.Default with { Name = "In" }] });

        await _effects.HandleImportBlockAction(new(groupID), _dispatcher);

        ImportBlockExportAction merge = Assert.IsType<ImportBlockExportAction>(Assert.Single(Edits()));
        Assert.Equal(groupID, merge.GroupID);
        Assert.Equal("In", Assert.Single(merge.Export.BlockList).Name);
    }

    // A group file is not a block, though both are JSON.
    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{ \"Group\": {} }")]
    public async Task ImportBlock_NotABlock_AddsNothing_AndSaysSo(string text)
    {
        _dialogs.TextToOpen = text;

        await _effects.HandleImportBlockAction(new(Guid.NewGuid()), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The block could not be imported: the file is not a block.");
    }

    [Fact]
    public async Task EveryCancelledImport_ChangesNothing_AndSaysNothing()
    {
        await _effects.HandleImportFilterAction(new(), _dispatcher);
        await _effects.HandleImportGroupsAction(new(), _dispatcher);
        await _effects.HandleImportBlockAction(new(Guid.NewGuid()), _dispatcher);

        Assert.Equal(3, _dispatcher.DispatchedList.Count);
        Assert.All(_dispatcher.DispatchedList, x => Assert.IsType<FilterFileFinishedAction>(x));
        Assert.Empty(_toasts.GetVisibleList());
    }

    [Fact]
    public async Task ImportFilter_ThatCannotBeOpened_SaysSo()
    {
        _dialogs.ThrowOnOpen = true;

        await _effects.HandleImportFilterAction(new(), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The filter could not be imported: file is locked");
    }

    [Fact]
    public async Task ImportGroups_ThatCannotBeOpened_SaysSo()
    {
        _dialogs.ThrowOnOpen = true;

        await _effects.HandleImportGroupsAction(new(), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The groups could not be imported: file is locked");
    }

    [Fact]
    public async Task ImportBlock_ThatCannotBeOpened_SaysSo()
    {
        _dialogs.ThrowOnOpen = true;

        await _effects.HandleImportBlockAction(new(Guid.NewGuid()), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The block could not be imported: file is locked");
    }

    [Fact]
    public async Task ExportGroup_ThatCannotBeWritten_SaysSo()
    {
        _dialogs.ThrowOnSave = true;

        await _effects.HandleExportGroupAction(new(FirstGroup.ID), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The group could not be exported: file is locked");
    }

    [Fact]
    public async Task ExportBlock_ThatCannotBeWritten_SaysSo()
    {
        _dialogs.ThrowOnSave = true;
        await _effects.HandleExportBlockAction(new(FirstGroup.BlockList[0].ID), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The block could not be exported: file is locked");
    }

    private void SetName(string name) => _state.Set(_state.Value.WithLibrary(Library.WithFilter(FilterID, f => f with { Name = name })));

    [Fact]
    public async Task ExportFilter_Saved_WritesJsonUnderTheFilterName_AndDeletesTheRecoveryCopy()
    {
        await _effects.HandleExportFilterAction(new(), _dispatcher);

        (string name, string extension, string content) = Assert.Single(_dialogs.SavedList);
        Assert.Equal("MyFilter", name);
        Assert.Equal("json", extension);
        Assert.Equal(ExportOfFilter, content);
        Assert.Equal(1, _store.DeleteCount);
        Assert.Empty(Edits());
    }

    [Fact]
    public async Task ExportFilter_SavingThrows_SaysSo_AndKeepsTheRecoveryCopy()
    {
        _dialogs.ThrowOnSave = true;

        await _effects.HandleExportFilterAction(new(), _dispatcher);

        Assert.Equal(0, _store.DeleteCount);
        Assert.Empty(Edits());
        AssertError("The filter could not be exported: file is locked");
    }

    [Fact]
    public async Task ExportFilter_Cancelled_KeepsTheRecoveryCopy_AndSaysNothing()
    {
        _dialogs.SaveResult = false;

        await _effects.HandleExportFilterAction(new(), _dispatcher);

        Assert.Equal(0, _store.DeleteCount);
        Assert.Empty(Edits());
        Assert.Empty(_toasts.GetVisibleList());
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
    public async Task ExportGroup_WritesTheGroupUnderFilterAndGroupName()
    {
        Guid id = FirstGroup.ID;

        await _effects.HandleExportGroupAction(new(id), _dispatcher);

        (string name, string extension, _) = Assert.Single(_dialogs.SavedList);
        Assert.Equal("MyFilter.Newgroup", name); // SanitizeFileName takes the space out
        Assert.Equal("json", extension);
    }

    [Fact]
    public async Task ExportGroup_UnknownGroup_WritesNothing()
    {
        await _effects.HandleExportGroupAction(new(Guid.NewGuid()), _dispatcher);

        Assert.Empty(_dialogs.SavedList);
        Assert.Empty(Edits());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    public async Task ImportFilter_NotAFilter_KeepsTheOpenFilter_AndSaysSo(string text)
    {
        _dialogs.TextToOpen = text;

        await _effects.HandleImportFilterAction(new(), _dispatcher);

        Assert.Empty(Edits());
        AssertError("The filter could not be imported: the file is not a filter.");
    }

    [Fact]
    public async Task ImportFilter_ValidJson_DispatchesTheImportedFilter()
    {
        _dialogs.TextToOpen = _store.SerializeExport(new() { Filter = new() { Name = "Imported" } });

        await _effects.HandleImportFilterAction(new(), _dispatcher);

        Assert.Equal("Imported", Assert.IsType<ImportFilterExportAction>(Assert.Single(Edits())).Export.Filter!.Name);
    }

    [Fact]
    public async Task ImportGroups_MergesEveryFile()
    {
        _dialogs.TextListToOpen = [GroupFile("One"), GroupFile("Two")];

        await _effects.HandleImportGroupsAction(new(), _dispatcher);

        Assert.Equal(["One", "Two"], Edits().Cast<ImportGroupExportAction>().Select(x => Assert.Single(x.Export.GroupList).Name));
        Assert.Empty(_toasts.GetVisibleList());
    }

    [Fact]
    public async Task ImportGroups_SkipsWhatIsNotAGroup_AndSaysSo()
    {
        _dialogs.TextListToOpen = ["not json", "{}", ExportOfFilter, GroupFile("One")];

        await _effects.HandleImportGroupsAction(new(), _dispatcher);

        Assert.Single(Edits().OfType<ImportGroupExportAction>());
        Assert.Equal("Skipped 3 files that are not groups.", WarningToast.Message);
    }

    private string GroupFile(string name) => _store.SerializeExport(new() { GroupList = [new LibraryGroup { Name = name }] });

    private List<Guid> SetGroups(params string[] nameList) => SetGroupsOf([], nameList);

    [Fact]
    public async Task ExportGroups_WritesOneFileForEach_IntoTheChosenFolder()
    {
        List<Guid> idList = SetGroups("Currency", "Gems", "Uniques");
        _dialogs.FolderToPick = "D:\\Out";

        await _effects.HandleExportGroupsAction(new([idList[0], idList[2]]), _dispatcher);

        Assert.Equal(["MyFilter.Currency", "MyFilter.Uniques"], _store.ExportList.Select(x => x.Name));
        Assert.All(_store.ExportList, x => Assert.Equal("D:\\Out", x.Folder));
        Assert.Equal("Currency", Assert.Single(_store.ReadFilterFile(_store.ExportList[0].Json)!.GroupList).Name);
        Assert.Equal(_settings.Value.Settings.FolderExport, Assert.Single(_dialogs.FolderList));
        Assert.Equal("Exported 2 groups.", Assert.Single(_toasts.GetVisibleList()).Message);
    }

    // Two groups may share a name, and the second must not overwrite the first.
    [Fact]
    public async Task ExportGroups_WithTheSameName_AreNumbered()
    {
        List<Guid> idList = SetGroups("Gems", "gems", "Gems");
        _dialogs.FolderToPick = "D:\\Out";

        await _effects.HandleExportGroupsAction(new(idList), _dispatcher);

        Assert.Equal(["MyFilter.Gems", "MyFilter.gems (2)", "MyFilter.Gems (3)"], _store.ExportList.Select(x => x.Name));
    }

    [Fact]
    public async Task ExportGroups_Cancelled_WritesNothing()
    {
        await _effects.HandleExportGroupsAction(new(SetGroups("Gems")), _dispatcher);

        Assert.Empty(_store.ExportList);
        Assert.Empty(_toasts.GetVisibleList());
    }
}
