using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Editing;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features;

// The copy of the filter that was open when the app last stopped, offered to the user at start. While an offer is pending nothing overwrites that copy.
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
    public static FilterRecoveryState ReduceFound(FilterRecoveryState state, RecoveryFoundAction action) => state with { Offer = action.Copy };

    [ReducerMethod]
    public static FilterRecoveryState ReduceRestore(FilterRecoveryState state, RecoveryRestoreAction action) => state with { Offer = null };

    [ReducerMethod]
    public static FilterRecoveryState ReduceDiscard(FilterRecoveryState state, RecoveryDiscardAction action) => state with { Offer = null };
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
        dispatcher.Dispatch(new ReplaceFilterAction(action.Copy.Filter));
        await store.DeleteRecovery();
    }

    [EffectMethod]
    public async Task HandleDiscard(RecoveryDiscardAction action, IDispatcher dispatcher)
    {
        await store.DeleteRecovery();
    }
}
