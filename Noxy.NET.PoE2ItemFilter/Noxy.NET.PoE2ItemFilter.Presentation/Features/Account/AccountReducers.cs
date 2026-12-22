using Fluxor;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

public static class AccountReducers
{
    [ReducerMethod(typeof(SignOutAction))]
    public static AccountState ReduceSignOut(AccountState state) => Busy(state);

    [ReducerMethod]
    public static AccountState ReduceSignIn(AccountState state, SignInAction action) => Busy(state);

    [ReducerMethod]
    public static AccountState ReduceSignInGoogle(AccountState state, SignInGoogleAction action) => Busy(state);

    [ReducerMethod]
    public static AccountState ReduceSignUp(AccountState state, SignUpAction action) => Busy(state);

    [ReducerMethod]
    public static AccountState ReduceLink(AccountState state, LinkAction action) => Busy(state);

    [ReducerMethod]
    public static AccountState ReduceLoaded(AccountState state, AccountLoadedAction action)
    {
        bool isSignedIn = action.Data?.IsSignedIn ?? false;
        bool isLinked = action.Data?.IsLinked ?? false;

        return state with
        {
            Address = action.Data?.Address ?? string.Empty,
            Email = action.Data?.Email ?? string.Empty,
            IsSignedIn = isSignedIn,
            IsLinked = isLinked,
            IsBusy = false,
            Link = isSignedIn && !isLinked ? state.Link : null,
            Owner = isSignedIn ? state.Owner : null,
            SyncProblem = isSignedIn ? state.SyncProblem : null
        };
    }

    [ReducerMethod]
    public static AccountState ReduceFailed(AccountState state, AccountFailedAction action) => state with { IsBusy = false, Problem = action.Message };

    [ReducerMethod]
    public static AccountState ReduceLinkChoice(AccountState state, AccountLinkChoiceAction action) => state with { IsBusy = false, Link = action.Counts };

    [ReducerMethod]
    public static AccountState ReduceOwnerLoaded(AccountState state, AccountOwnerLoadedAction action) => state with { Owner = action.Owner };

    [ReducerMethod]
    public static AccountState ReduceSyncReported(AccountState state, SyncReportedAction action) => state with { SyncProblem = action.Problem };

    private static AccountState Busy(AccountState state) => state with { IsBusy = true, Problem = null };
}
