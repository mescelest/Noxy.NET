using Fluxor;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Files;

public static class FilterFileReducers
{
    [ReducerMethod]
    public static FilterFileState ReduceExportFilter(FilterFileState state, ExportFilterAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceImportFilter(FilterFileState state, ImportFilterAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceExportGroup(FilterFileState state, ExportGroupAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceExportGroups(FilterFileState state, ExportGroupsAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceImportGroups(FilterFileState state, ImportGroupsAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceExportBlock(FilterFileState state, ExportBlockAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceImportBlock(FilterFileState state, ImportBlockAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceSaveFilter(FilterFileState state, SaveFilterAction action) => Started(state);

    [ReducerMethod]
    public static FilterFileState ReduceFinished(FilterFileState state, FilterFileFinishedAction action) => state.RunningCount == 0 ? state : state with { RunningCount = state.RunningCount - 1 };

    private static FilterFileState Started(FilterFileState state) => state with { RunningCount = state.RunningCount + 1 };
}
