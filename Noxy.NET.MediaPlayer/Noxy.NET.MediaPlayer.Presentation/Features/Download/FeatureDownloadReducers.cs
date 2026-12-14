using Fluxor;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Download;

public static class FeatureDownloadReducers
{
    [ReducerMethod]
    public static FeatureDownloadState ReduceChanged(FeatureDownloadState state, ActionDownloadChanged action)
    {
        return state.Progress == action.Progress ? state : state with { Progress = action.Progress };
    }
}
