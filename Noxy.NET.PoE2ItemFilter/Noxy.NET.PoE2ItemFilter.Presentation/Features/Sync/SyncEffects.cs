using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Presentation.Services;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Sync;

// Whatever changes the library from outside goes through a load, which nothing can be edited during.
public class SyncEffects(ILibrarySync sync, ILibraryFlush library, IState<SyncState> state, IState<LibraryState> stateLibrary)
{
    [EffectMethod(typeof(SyncApplyAction))]
    public async Task HandleApply(SyncApplyAction action, IDispatcher dispatcher)
    {
        await library.Flush();
        sync.Answer(state.Value.ChoiceMap);
        dispatcher.Dispatch(new LibraryLoadAction());
    }

    [EffectMethod(typeof(SyncRetryAction))]
    public async Task HandleRetry(SyncRetryAction action, IDispatcher dispatcher)
    {
        if (state.Value.ConflictList.Count > 0 || stateLibrary.Value.IsLoading) return;

        try
        {
            if (!await sync.HasUnsent()) return;

            await library.Flush();
            if (await sync.Retry() && !stateLibrary.Value.IsLoading) dispatcher.Dispatch(new LibraryLoadAction());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The files could not be read or written now; the next minute tries again.
        }
    }
}
