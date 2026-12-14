using Noxy.NET.PoE2ItemFilter.Presentation.Features.Files;

namespace Noxy.NET.Test.PoE2ItemFilter;

// Whether a file operation is running: compile and save waits until none is.
public class FilterFileStateTest
{
    private static List<FilterFileState> EveryStart(FilterFileState state) =>
    [
        FilterFileReducers.ReduceExportFilter(state, new()),
        FilterFileReducers.ReduceImportFilter(state, new()),
        FilterFileReducers.ReduceExportGroup(state, new(Guid.NewGuid())),
        FilterFileReducers.ReduceExportGroups(state, new([])),
        FilterFileReducers.ReduceImportGroups(state, new()),
        FilterFileReducers.ReduceExportBlock(state, new(Guid.NewGuid(), Guid.NewGuid())),
        FilterFileReducers.ReduceImportBlock(state, new(Guid.NewGuid())),
        FilterFileReducers.ReduceSaveFilter(state, new())
    ];

    [Fact]
    public void EveryOperation_CountsAsRunning_WhenItStarts()
    {
        Assert.False(new FilterFileState().IsBusy);
        Assert.All(EveryStart(new()), x => Assert.Equal(1, x.RunningCount));
    }

    // Ctrl+S while an import dialog is open: busy until both are done.
    [Fact]
    public void TwoOperations_AreBusy_UntilBothAreDone()
    {
        FilterFileState state = FilterFileReducers.ReduceSaveFilter(FilterFileReducers.ReduceImportFilter(new(), new()), new());

        state = FilterFileReducers.ReduceFinished(state, new());
        Assert.True(state.IsBusy);

        state = FilterFileReducers.ReduceFinished(state, new());
        Assert.False(state.IsBusy);
    }

    [Fact]
    public void Finished_WithNothingRunning_ChangesNothing()
    {
        FilterFileState idle = new();

        Assert.Same(idle, FilterFileReducers.ReduceFinished(idle, new()));
    }
}
