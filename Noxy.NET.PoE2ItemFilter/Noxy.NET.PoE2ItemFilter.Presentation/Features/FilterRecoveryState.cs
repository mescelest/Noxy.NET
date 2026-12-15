using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

// The copy of the library as it was when the app last stopped and not written to library.json, offered to the user at start. While an offer is pending nothing overwrites that copy.
[FeatureState]
public record FilterRecoveryState
{
    public RecoveryCopy? Offer { get; init; }
}

public record RecoveryCheckAction;
public record RecoveryFoundAction(RecoveryCopy Copy);

// Carries the copy: Fluxor runs the reducers before the effects, so the offer is already cleared in the state when the effect runs.
public record RecoveryRestoreAction(RecoveryCopy Copy);
public record RecoveryDiscardAction;

public static class FilterRecoveryReducers
{
    [ReducerMethod]
    public static FilterRecoveryState ReduceFound(FilterRecoveryState state, RecoveryFoundAction action) => new() { Offer = action.Copy };

    [ReducerMethod]
    public static FilterRecoveryState ReduceRestore(FilterRecoveryState state, RecoveryRestoreAction action) => new() { Offer = null };

    [ReducerMethod]
    public static FilterRecoveryState ReduceDiscard(FilterRecoveryState state, RecoveryDiscardAction action) => new() { Offer = null };
}

public class FilterRecoveryEffects(IFilterStore store)
{
    [EffectMethod]
    public async Task HandleCheck(RecoveryCheckAction action, IDispatcher dispatcher)
    {
        RecoveryCopy? copy = await store.ReadRecovery();
        if (copy is not null) dispatcher.Dispatch(new RecoveryFoundAction(copy));
    }

    [EffectMethod]
    public async Task HandleRestore(RecoveryRestoreAction action, IDispatcher dispatcher)
    {
        dispatcher.Dispatch(new ReplaceLibraryAction(action.Copy.Library));
        await store.DeleteRecovery();
    }

    [EffectMethod]
    public async Task HandleDiscard(RecoveryDiscardAction action, IDispatcher dispatcher)
    {
        await store.DeleteRecovery();
    }
}
