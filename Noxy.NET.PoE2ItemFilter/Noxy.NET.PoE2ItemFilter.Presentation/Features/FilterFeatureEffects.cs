using Fluxor;
using Noxy.NET.Extensions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Domain.Models;
using Noxy.NET.PoE2ItemFilter.Domain.Services;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

public class FilterFeatureEffects(FilterCompilerService compiler, IFilterStore store, IFileDialogs dialogs, IState<FilterFeatureState> state, IDispatcher dispatcher)
{
    private const string DefaultFilterName = "filter";
    private const string DefaultGroupName = "group";

    private const string JsonExtension = "json";
    private const string FilterExtension = "filter";

    private const string TitleImportFilter = "Open a filter";
    private const string TitleImportGroup = "Import a group";

    [EffectMethod]
    public Task HandleExportGroupAction(FilterFeatureReducers.ExportGroupAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            FilterGroup targetGroup = FilterFeatureState.SelectGroup(action.GroupID)(state.Value);
            if (targetGroup == FilterGroup.Default) return new FilterFeatureReducers.ExportGroupSuccessAction();

            HashSet<Guid> listColorID = [];
            foreach (FilterBlock block in targetGroup.BlockList)
            {
                foreach (FilterRule rule in block.RuleList)
                {
                    if (rule is FilterRule<FilterColor?> { Value: { } color })
                    {
                        listColorID.Add(color.ID);
                    }
                }
            }

            List<FilterColorExport> listColor = [.. from kvp in state.Value.Filter.CustomColorCollection from color in kvp.Value where listColorID.Contains(color.ID) select new FilterColorExport(kvp.Key, color)];
            FilterGroupExport package = new(targetGroup, listColor);

            await dialogs.SaveText($"{GetFilterName()}.{GetGroupName(targetGroup)}", JsonExtension, store.SerializeGroup(package));
            return new FilterFeatureReducers.ExportGroupSuccessAction();
        });
    }

    [EffectMethod]
    public Task HandleImportGroupAction(FilterFeatureReducers.ImportGroupAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            string? text = await dialogs.OpenText(TitleImportGroup, JsonExtension);
            if (string.IsNullOrWhiteSpace(text)) return new FilterFeatureReducers.ImportGroupSuccessAction();

            FilterGroupExport? package = store.DeserializeGroup(text);
            if (package?.Group is null) return new FilterFeatureReducers.ImportGroupSuccessAction();

            dispatcher.Dispatch(new FilterFeatureReducers.MergeGroupAndColorsAction(package.Group, package.ColorList));
            return new FilterFeatureReducers.ImportGroupSuccessAction();
        });
    }

    [EffectMethod]
    public Task HandleExportFilterAction(FilterFeatureReducers.ExportFilterAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            bool saved = await dialogs.SaveText(GetFilterName(), JsonExtension, store.SerializeFilter(state.Value.Filter));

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
            string? text = await dialogs.OpenText(TitleImportFilter, JsonExtension);
            Filter? imported = string.IsNullOrWhiteSpace(text) ? null : store.DeserializeFilter(text);

            return new FilterFeatureReducers.ImportFilterSuccessAction(imported ?? state.Value.Filter);
        });
    }

    [EffectMethod]
    public Task HandleSaveFilterAction(FilterFeatureReducers.SaveFilterAction action, IDispatcher _)
    {
        return RunSafe(async () =>
        {
            await dialogs.SaveText(GetFilterName(), FilterExtension, compiler.Compile(state.Value.Filter));
            return new FilterFeatureReducers.SaveFilterSuccessAction();
        });
    }

    private string GetFilterName()
    {
        return !string.IsNullOrWhiteSpace(state.Value.Filter.Name) ? state.Value.Filter.Name.SanitizeFileName() : DefaultFilterName;
    }

    private static string GetGroupName(FilterGroup group)
    {
        return !string.IsNullOrWhiteSpace(group.Name) ? group.Name.SanitizeFileName() : DefaultGroupName;
    }

    private async Task RunSafe(Func<Task<object>> process)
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
