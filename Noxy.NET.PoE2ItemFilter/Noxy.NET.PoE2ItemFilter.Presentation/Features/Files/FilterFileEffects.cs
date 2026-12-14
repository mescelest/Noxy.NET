using Fluxor;
using Noxy.NET.Extensions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Files;

public class FilterFileEffects(FilterCompilerService compiler, IFilterStore store, IFileDialogs dialogs, IToastService toasts, IState<FilterState> state, IState<SettingsState> settings, IDispatcher dispatcher)
{
    private const string DefaultFilterName = "filter";
    private const string DefaultGroupName = "group";
    private const string DefaultBlockName = "block";

    private const string JsonExtension = "json";
    private const string FilterExtension = "filter";

    private const string TitleImportFilter = "Open a filter";
    private const string TitleImportGroup = "Import groups";
    private const string TitleExportGroups = "Export groups to";
    private const string TitleImportBlock = "Import a block";

    private string FolderExport => settings.Value.Settings.FolderExport;

    [EffectMethod]
    public Task HandleExportGroupAction(ExportGroupAction action, IDispatcher _)
    {
        return Run("The group could not be exported", async () =>
        {
            if (FilterSelectors.SelectGroup(action.GroupID)(state.Value) is not { } group) return;

            FilterGroupExport package = new(group, ColorsUsedBy(group.BlockList));
            await SaveExport($"{GetFilterName()}.{GetGroupName(group)}", store.SerializeGroup(package));
        });
    }

    // Any number of files at once. One that is not a group is skipped, and the rest come in.
    [EffectMethod]
    public Task HandleImportGroupsAction(ImportGroupsAction action, IDispatcher _)
    {
        return Run("The groups could not be imported", async () =>
        {
            int skipped = 0;
            foreach (string text in await dialogs.OpenTextList(TitleImportGroup, JsonExtension, FolderExport))
            {
                if (store.DeserializeGroup(text) is { } package) dispatcher.Dispatch(new MergeGroupAction(package.Group, package.ColorList));
                else skipped++;
            }

            if (skipped > 0) toasts.ShowWarning($"Skipped {CountText.Of(skipped, "file")} that {(skipped == 1 ? "is not a group" : "are not groups")}.");
        });
    }

    // One file for each group, so each can be imported on its own, into a folder the user picks once.
    [EffectMethod]
    public Task HandleExportGroupsAction(ExportGroupsAction action, IDispatcher _)
    {
        return Run("The groups could not be exported", async () =>
        {
            store.PrepareFolder(FolderExport);
            string? folder = await dialogs.PickFolder(TitleExportGroups, FolderExport);
            if (folder is null) return;

            List<FilterGroup> groupList = [.. state.Value.Filter.GroupList.Where(x => action.GroupIDList.Contains(x.ID))];
            HashSet<string> usedNameSet = new(StringComparer.OrdinalIgnoreCase);

            foreach (FilterGroup group in groupList)
            {
                string name = Unused($"{GetFilterName()}.{GetGroupName(group)}", usedNameSet);
                await store.WriteExport(folder, name, store.SerializeGroup(new(group, ColorsUsedBy(group.BlockList))));
            }

            toasts.ShowSuccess($"Exported {CountText.Of(groupList.Count, "group")}.");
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
        return Run("The filter could not be exported", async () =>
        {
            bool saved = await SaveExport(GetFilterName(), store.SerializeFilter(state.Value.Filter));

            // The file now holds what is open, so the copy kept for recovery is no longer needed.
            if (saved) await store.DeleteRecovery();
        });
    }

    [EffectMethod]
    public Task HandleImportFilterAction(ImportFilterAction action, IDispatcher _)
    {
        const string failure = "The filter could not be imported";

        return Run(failure, async () =>
        {
            string? text = await dialogs.OpenText(TitleImportFilter, JsonExtension, FolderExport);
            if (text is null) return;

            if (store.DeserializeFilter(text) is { } imported) dispatcher.Dispatch(new ReplaceFilterAction(imported));
            else toasts.ShowError($"{failure}: the file is not a filter.");
        });
    }

    [EffectMethod]
    public Task HandleExportBlockAction(ExportBlockAction action, IDispatcher _)
    {
        return Run("The block could not be exported", async () =>
        {
            if (FilterSelectors.SelectBlock(action.GroupID, action.BlockID)(state.Value) is not { } block) return;

            FilterBlockExport package = new(block, ColorsUsedBy([block]));
            await SaveExport($"{GetFilterName()}.{GetBlockName(block)}", store.SerializeBlock(package));
        });
    }

    [EffectMethod]
    public Task HandleImportBlockAction(ImportBlockAction action, IDispatcher _)
    {
        const string failure = "The block could not be imported";

        return Run(failure, async () =>
        {
            string? text = await dialogs.OpenText(TitleImportBlock, JsonExtension, FolderExport);
            if (text is null) return;

            if (store.DeserializeBlock(text) is { Block: { } block } package) dispatcher.Dispatch(new MergeBlockAction(action.GroupID, block, package.ColorList));
            else toasts.ShowError($"{failure}: the file is not a block.");
        });
    }

    // Compile and save writes straight to where the game reads: no dialog.
    [EffectMethod]
    public Task HandleSaveFilterAction(SaveFilterAction action, IDispatcher _)
    {
        return Run("The filter could not be saved", CompileAndSave);
    }

    private async Task CompileAndSave()
    {
        FilterCompileResult result = compiler.Compile(state.Value.Filter);
        string name = GetFilterName();

        if (!await store.WriteCompiled(settings.Value.Settings.FolderGame, name, result.Text))
        {
            toasts.ShowError("The Path of Exile 2 folder does not exist. Choose it under Settings.");
            return;
        }

        if (settings.Value.Settings.IsExportingOnSave)
        {
            await store.WriteExport(FolderExport, name, store.SerializeFilter(state.Value.Filter));

            // The file now holds what is open, so the copy kept for recovery is no longer needed.
            await store.DeleteRecovery();
        }

        toasts.ShowSuccess($"Saved {name}.filter to the Path of Exile 2 folder.");
        WarnAboutLeftOut(result);
    }

    // Asks where to save an export, starting in the export folder.
    private Task<bool> SaveExport(string name, string json)
    {
        store.PrepareFolder(FolderExport);

        return dialogs.SaveText(name, JsonExtension, json, FolderExport);
    }

    private List<FilterColorExport> ColorsUsedBy(IEnumerable<FilterBlock> blockList)
    {
        HashSet<Guid> listColorID = [.. blockList.SelectMany(block => block.RuleList).OfType<FilterRule<FilterColor?>>().Where(rule => rule.Value is not null).Select(rule => rule.Value!.ID)];

        return [.. from kvp in state.Value.Filter.CustomColorCollection from color in kvp.Value where listColorID.Contains(color.ID) select new FilterColorExport(kvp.Key, color)];
    }

    // A block is only skipped when its items were left out, so no items means nothing to say.
    private void WarnAboutLeftOut(FilterCompileResult result)
    {
        if (result.ItemsLeftOut == 0) return;

        List<string> partList = [CountText.Of(result.ItemsLeftOut, "item")];
        if (result.BlocksSkipped > 0) partList.Add(CountText.Of(result.BlocksSkipped, "block"));

        toasts.ShowWarning($"Left out of the compiled filter: {string.Join(", ", partList)}.");
    }

    private string GetFilterName()
    {
        return !string.IsNullOrWhiteSpace(state.Value.Filter.Name) ? state.Value.Filter.Name.SanitizeFileName() : DefaultFilterName;
    }

    private static string GetBlockName(FilterBlock block)
    {
        return !string.IsNullOrWhiteSpace(block.Name) ? block.Name.SanitizeFileName() : DefaultBlockName;
    }

    private static string GetGroupName(FilterGroup group)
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
