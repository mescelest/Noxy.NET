using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Features.Session;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

public static class FeatureRightsReducers
{
    [ReducerMethod]
    public static FeatureRightsState ReduceLoaded(FeatureRightsState state, ActionRightsLoaded action)
    {
        return state with { CanInvite = action.CanInvite, IsAdministrator = action.IsAdministrator, Email = action.Email, RoleName = action.RoleName, IsLoaded = true, LoadMessage = null };
    }

    [ReducerMethod]
    public static FeatureRightsState ReduceFailed(FeatureRightsState state, ActionRightsFailed action)
    {
        return state with { LoadMessage = action.Message };
    }

    // Signing out forgets the rights. A session that is only offline keeps them, so the buttons stay where they were.
    [ReducerMethod]
    public static FeatureRightsState ReduceSessionChanged(FeatureRightsState state, ActionSessionChanged action)
    {
        return action.HasSession ? state : new();
    }
}
