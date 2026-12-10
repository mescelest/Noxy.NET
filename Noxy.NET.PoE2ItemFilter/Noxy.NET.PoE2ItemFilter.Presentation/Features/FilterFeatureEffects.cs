using Fluxor;
using Noxy.NET.Extensions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;
using Noxy.NET.PoE2ItemFilter.Presentation.Text;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

public class FilterFeatureEffects(FilterCompilerService compiler, IFilterStore store, IFileDialogs dialogs, IToastService toasts, IState<FilterFeatureState> state, IState<SettingsState> settings, IDispatcher dispatcher)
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
    public Task HandleExportGroupAction(FilterFeatureReducers.ExportGroupAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            FilterGroup targetGroup = FilterFeatureState.SelectGroup(action.GroupID)(state.Value);
            if (targetGroup == FilterGroup.Default) return new FilterFeatureReducers.ExportGroupSuccessAction();

            FilterGroupExport package = new(targetGroup, ColorsUsedBy(targetGroup.BlockList));

            await SaveExport($"{GetFilterName()}.{GetGroupName(targetGroup)}", store.SerializeGroup(package));
            return new FilterFeatureReducers.ExportGroupSuccessAction();
        });
    }

    // Any number of files at once. One that is not a group is skipped, and the rest come in.
    [EffectMethod]
    public Task HandleImportGroupAction(FilterFeatureReducers.ImportGroupAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            int skipped = 0;
            foreach (string text in await dialogs.OpenTextList(TitleImportGroup, JsonExtension, FolderExport))
            {
                if (store.DeserializeGroup(text) is { } package) dispatcher.Dispatch(new FilterFeatureReducers.MergeGroupAndColorsAction(package.Group, package.ColorList));
                else skipped++;
            }

            if (skipped > 0) toasts.ShowWarning($"Skipped {CountText.Of(skipped, "file")} that {(skipped == 1 ? "is not a group" : "are not groups")}.");

            return new FilterFeatureReducers.ImportGroupSuccessAction();
        });
    }

    // One file for each group, so each can be imported on its own, into a folder the user picks once.
    [EffectMethod]
    public Task HandleExportGroupsAction(FilterFeatureReducers.ExportGroupsAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            store.PrepareFolder(FolderExport);
            string? folder = await dialogs.PickFolder(TitleExportGroups, FolderExport);
            if (folder is null) return null;

            List<FilterGroup> groupList = [.. state.Value.Filter.GroupList.Where(x => action.GroupIDList.Contains(x.ID))];
            HashSet<string> usedNameSet = new(StringComparer.OrdinalIgnoreCase);

            try
            {
                foreach (FilterGroup group in groupList)
                {
                    string name = Unused($"{GetFilterName()}.{GetGroupName(group)}", usedNameSet);
                    await store.WriteExport(folder, name, store.SerializeGroup(new(group, ColorsUsedBy(group.BlockList))));
                }
            }
            catch (Exception e)
            {
                toasts.ShowError($"The groups could not be exported: {e.Message}");
                return null;
            }

            toasts.ShowSuccess($"Exported {CountText.Of(groupList.Count, "group")}.");

            return null;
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
    public Task HandleExportFilterAction(FilterFeatureReducers.ExportFilterAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            bool saved = await SaveExport(GetFilterName(), store.SerializeFilter(state.Value.Filter));

            // The file now holds what is open, so the copy kept for recovery is no longer needed.
            if (saved) await store.DeleteRecovery();

            return new FilterFeatureReducers.ExportFilterSuccessAction();
        });
    }

    [EffectMethod]
    public Task HandleImportFilterAction(FilterFeatureReducers.ImportFilterAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            string? text = await dialogs.OpenText(TitleImportFilter, JsonExtension, FolderExport);
            Filter? imported = string.IsNullOrWhiteSpace(text) ? null : store.DeserializeFilter(text);

            return new FilterFeatureReducers.ImportFilterSuccessAction(imported ?? state.Value.Filter);
        });
    }

    [EffectMethod]
    public Task HandleExportBlockAction(FilterFeatureReducers.ExportBlockAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            if (!state.Value.Filter.TryGetBlock(action.GroupID, action.BlockID, out FilterGroup? _, out FilterBlock? block)) return null;

            FilterBlockExport package = new(block, ColorsUsedBy([block]));
            await SaveExport($"{GetFilterName()}.{GetBlockName(block)}", store.SerializeBlock(package));

            return null;
        });
    }

    [EffectMethod]
    public Task HandleImportBlockAction(FilterFeatureReducers.ImportBlockAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            string? text = await dialogs.OpenText(TitleImportBlock, JsonExtension, FolderExport);
            if (string.IsNullOrWhiteSpace(text)) return null;

            FilterBlockExport? package = store.DeserializeBlock(text);

            return package?.Block is null ? null : new FilterFeatureReducers.MergeBlockAndColorsAction(action.GroupID, package.Block, package.ColorList);
        });
    }

    // Compile and save writes straight to where the game reads: no dialog.
    [EffectMethod]
    public Task HandleSaveFilterAction(FilterFeatureReducers.SaveFilterAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            try
            {
                await CompileAndSave();
            }
            catch (Exception e)
            {
                // Without a dialog there is nothing else to show that it went wrong.
                toasts.ShowError($"The filter could not be saved: {e.Message}");
                throw;
            }

            return new FilterFeatureReducers.SaveFilterSuccessAction();
        });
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

    private async Task RunSafe(Func<Task<object?>> process)
    {
        object? successAction = null;
        try
        {
            successAction = await process();
        }
        catch (Exception)
        {
            // A locked file or a missing window must not leave the app loading for good.
            successAction = new FilterFeatureReducers.LoadFailedAction();
        }
        finally
        {
            if (successAction is not null) dispatcher.Dispatch(successAction);
        }
    }
}
