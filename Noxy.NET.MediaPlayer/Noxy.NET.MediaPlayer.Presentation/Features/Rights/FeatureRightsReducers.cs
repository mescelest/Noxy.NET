using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Features.Session;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

public static class FeatureRightsReducers
{
    [ReducerMethod]
    public static FeatureRightsState ReduceLoaded(FeatureRightsState state, ActionRightsLoaded action)
    {
        return state with { Rights = action.Rights, Email = action.Email, RoleName = action.RoleName, Mode = action.Mode, IsLoaded = true, LoadMessage = null };
    }

    [ReducerMethod]
    public static FeatureRightsState ReduceModeChanged(FeatureRightsState state, ActionRightsModeChanged action)
    {
        return state with { Mode = action.Mode };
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
