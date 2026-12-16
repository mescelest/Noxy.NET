using Fluxor;
using Noxy.NET.Shared.Extensions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Files;

public class FilterFileEffects(FilterCompilerService compiler, IFilterStore store, IFileDialogs dialogs, IToastService toasts, IState<LibraryState> state, IState<SettingsState> settings, IDispatcher dispatcher)
{
    private static string DefaultFilterName => PresentationTexts.NounFilter;
    private static string DefaultGroupName => PresentationTexts.NounGroup;
    private static string DefaultBlockName => PresentationTexts.NounBlock;

    private const string JsonExtension = "json";

    private static string TitleImportFilter => PresentationTexts.OpenAFilter;
    private static string TitleImportGroup => PresentationTexts.ImportGroups;
    private static string TitleExportGroups => PresentationTexts.ExportGroupsTo;
    private static string TitleImportBlock => PresentationTexts.ImportABlock;

    private string FolderExport => settings.Value.Settings.FolderExport;

    private Library Library => state.Value.Library;

    // The open filter, or null when none is: then there is nothing to name or compile.
    private Filter? OpenFilter => state.Value.OpenFilter;

    [EffectMethod]
    public Task HandleExportGroupAction(ExportGroupAction action, IDispatcher _)
    {
        return Run(PresentationTexts.TheGroupCouldNotBeExported, async () =>
        {
            if (!Library.TryGetGroup(action.GroupID, out LibraryGroup? group)) return;

            await SaveExport($"{GetFilterName()}.{GetGroupName(group)}", store.SerializeExport(Library.ClosureOf(LibraryItemKindEnum.Group, group.ID).Export));
        });
    }

    // Any number of files at once. One that is not a group file is skipped, and the rest come in.
    [EffectMethod]
    public Task HandleImportGroupsAction(ImportGroupsAction action, IDispatcher _)
    {
        return Run(PresentationTexts.TheGroupsCouldNotBeImported, async () =>
        {
            int skipped = 0;
            foreach (string text in await dialogs.OpenTextList(TitleImportGroup, JsonExtension, FolderExport))
            {
                if (store.ReadFilterFile(text) is { Filter: null, GroupList.Count: > 0 } export) dispatcher.Dispatch(new ImportGroupExportAction(export));
                else skipped++;
            }

            if (skipped > 0) toasts.ShowWarning(string.Format(PresentationTexts.SkippedThat, CountText.Of(skipped, PresentationTexts.NounFile), skipped == 1 ? PresentationTexts.IsNotAGroup : PresentationTexts.AreNotGroups));
        });
    }

    // One file for each group, so each can be imported on its own, into a folder the user picks once.
    [EffectMethod]
    public Task HandleExportGroupsAction(ExportGroupsAction action, IDispatcher _)
    {
        return Run(PresentationTexts.TheGroupsCouldNotBeExported, async () =>
        {
            store.PrepareFolder(FolderExport);
            string? folder = await dialogs.PickFolder(TitleExportGroups, FolderExport);
            if (folder is null) return;

            List<LibraryGroup> groupList = [.. Library.GroupList.Where(x => action.GroupIDList.Contains(x.ID))];
            HashSet<string> usedNameSet = new(StringComparer.OrdinalIgnoreCase);

            foreach (LibraryGroup group in groupList)
            {
                string name = Unused($"{GetFilterName()}.{GetGroupName(group)}", usedNameSet);
                await store.WriteExport(folder, name, store.SerializeExport(Library.ClosureOf(LibraryItemKindEnum.Group, group.ID).Export));
            }

            toasts.ShowSuccess(string.Format(PresentationTexts.Exported, CountText.Of(groupList.Count, PresentationTexts.NounGroup)));
        });
    }

    // The name, numbered if an earlier file of this export has it: two groups may share a name.
    private static string Unused(string name, HashSet<string> usedNameSet)
    {
        string candidate = name;
        for (int number = 2; !usedNameSet.Add(candidate); number++) candidate = $"{name} ({number})";

        return candidate;
    }

    [EffectMethod]
    public Task HandleExportFilterAction(ExportFilterAction action, IDispatcher _)
    {
        return Run(PresentationTexts.TheFilterCouldNotBeExported, async () =>
        {
            if (OpenFilter is not { } filter) return;

            bool saved = await SaveExport(GetFilterName(), store.SerializeExport(Library.ClosureOf(LibraryItemKindEnum.Filter, filter.ID).Export));

            // The file now holds what is open, so the copy kept for recovery is no longer needed.
            if (saved) await store.DeleteRecovery();
        });
    }

    [EffectMethod]
    public Task HandleImportFilterAction(ImportFilterAction action, IDispatcher _)
    {
        string failure = PresentationTexts.TheFilterCouldNotBeImported;

        return Run(failure, async () =>
        {
            string? text = await dialogs.OpenText(TitleImportFilter, JsonExtension, FolderExport);
            if (text is null) return;

            if (store.ReadFilterFile(text) is { Filter: not null } imported) dispatcher.Dispatch(new ImportFilterExportAction(imported));
            else toasts.ShowError(string.Format(PresentationTexts.TheFileIsNotAFilter, failure));
        });
    }

    [EffectMethod]
    public Task HandleExportBlockAction(ExportBlockAction action, IDispatcher _)
    {
        return Run(PresentationTexts.TheBlockCouldNotBeExported, async () =>
        {
            if (!Library.TryGetBlock(action.BlockID, out FilterBlock? block)) return;

            await SaveExport($"{GetFilterName()}.{GetBlockName(block)}", store.SerializeExport(Library.ClosureOf(LibraryItemKindEnum.Block, block.ID).Export));
        });
    }

    [EffectMethod]
    public Task HandleImportBlockAction(ImportBlockAction action, IDispatcher _)
    {
        string failure = PresentationTexts.TheBlockCouldNotBeImported;

        return Run(failure, async () =>
        {
            string? text = await dialogs.OpenText(TitleImportBlock, JsonExtension, FolderExport);
            if (text is null) return;

            if (store.ReadFilterFile(text) is { Filter: null, GroupList.Count: 0, BlockList.Count: > 0 } export) dispatcher.Dispatch(new ImportBlockExportAction(action.GroupID, export));
            else toasts.ShowError(string.Format(PresentationTexts.TheFileIsNotABlock, failure));
        });
    }

    // Compile and save writes straight to where the game reads: no dialog.
    [EffectMethod]
    public Task HandleSaveFilterAction(SaveFilterAction action, IDispatcher _)
    {
        return Run(PresentationTexts.TheFilterCouldNotBeSaved, CompileAndSave);
    }

    private async Task CompileAndSave()
    {
        if (OpenFilter is not { } filter) return;

        FilterCompileResult result = compiler.Compile(Library, filter.ID);
        string name = GetFilterName();

        if (!await store.WriteCompiled(settings.Value.Settings.FolderGame, name, result.Text))
        {
            toasts.ShowError(PresentationTexts.ThePathOfExile2Folder);
            return;
        }

        if (settings.Value.Settings.IsExportingOnSave)
        {
            await store.WriteExport(FolderExport, name, store.SerializeExport(Library.ClosureOf(LibraryItemKindEnum.Filter, filter.ID).Export));

            // The file now holds what is open, so the copy kept for recovery is no longer needed.
            await store.DeleteRecovery();
        }

        toasts.ShowSuccess(string.Format(PresentationTexts.SavedFilterToThePathOf, name));
        WarnAboutErrors(result);
        WarnAboutLeftOut(result);
    }

    // Asks where to save an export, starting in the export folder.
    private Task<bool> SaveExport(string name, string json)
    {
        store.PrepareFolder(FolderExport);

        return dialogs.SaveText(name, JsonExtension, json, FolderExport);
    }

    // Something the filter names is gone from the library: the rest was compiled.
    private void WarnAboutErrors(FilterCompileResult result)
    {
        foreach (string error in result.ErrorList) toasts.ShowWarning(error);
    }

    // A block is only skipped when its items were left out, so no items means nothing to say.
    private void WarnAboutLeftOut(FilterCompileResult result)
    {
        if (result.ItemsLeftOut == 0) return;

        List<string> partList = [CountText.Of(result.ItemsLeftOut, PresentationTexts.NounItem)];
        if (result.BlocksSkipped > 0) partList.Add(CountText.Of(result.BlocksSkipped, PresentationTexts.NounBlock));

        toasts.ShowWarning(string.Format(PresentationTexts.LeftOutOfTheCompiledFilter, string.Join(", ", partList)));
    }

    private string GetFilterName()
    {
        return OpenFilter is { } filter && !string.IsNullOrWhiteSpace(filter.Name) ? filter.Name.SanitizeFileName() : DefaultFilterName;
    }

    private static string GetBlockName(FilterBlock block)
    {
        return !string.IsNullOrWhiteSpace(block.Name) ? block.Name.SanitizeFileName() : DefaultBlockName;
    }

    private static string GetGroupName(LibraryGroup group)
    {
        return !string.IsNullOrWhiteSpace(group.Name) ? group.Name.SanitizeFileName() : DefaultGroupName;
    }

    // A dialog and a disk can fail in many ways, and there is nowhere else to show that one did.
    private async Task Run(string failureText, Func<Task> process)
    {
        try
        {
            await process();
        }
        catch (Exception e)
        {
            toasts.ShowError($"{failureText}: {e.Message}");
        }
        finally
        {
            dispatcher.Dispatch(new FilterFileFinishedAction());
        }
    }
}
