using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.Download;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Features.Player;
using Noxy.NET.MediaPlayer.Presentation.Features.Session;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

// The bridge sends what the services hold after every change of them, also when that is what the screens have already. Fluxor redraws every component that reads a state for each new instance of it, so the same data must give the same instance.
public class FeatureUnchangedStateTest
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();

    private static ActionLibraryStateLoaded Files(params (Guid ID, FileSyncStateEnum State)[] list) => new([.. list.Select(x => new FileState(x.ID, x.State, null))]);

    [Fact]
    public void TheSameFileStates_GiveTheSameState_AndOtherOnesDoNot()
    {
        FeatureLibraryState state = FeatureLibraryReducers.ReduceStateLoaded(new(), Files((First, FileSyncStateEnum.OnDevice), (Second, FileSyncStateEnum.Downloading)));

        Assert.Same(state, FeatureLibraryReducers.ReduceStateLoaded(state, Files((Second, FileSyncStateEnum.Downloading), (First, FileSyncStateEnum.OnDevice))));
        Assert.Equal(FileSyncStateEnum.Failed, FeatureLibraryReducers.ReduceStateLoaded(state, Files((First, FileSyncStateEnum.OnDevice), (Second, FileSyncStateEnum.Failed))).StateMap[Second]);
        Assert.Single(FeatureLibraryReducers.ReduceStateLoaded(state, Files((First, FileSyncStateEnum.OnDevice))).StateMap);
        Assert.Equal(2, FeatureLibraryReducers.ReduceStateLoaded(state, Files((First, FileSyncStateEnum.OnDevice), (Guid.NewGuid(), FileSyncStateEnum.Downloading))).StateMap.Count);
    }

    [Fact]
    public void TheSameOutdatedFiles_GiveTheSameState_AndOtherOnesDoNot()
    {
        FeatureLibraryState empty = new();
        Assert.Same(empty, FeatureLibraryReducers.ReduceOutdatedLoaded(empty, new([])));

        FeatureLibraryState state = FeatureLibraryReducers.ReduceOutdatedLoaded(empty, new([First]));
        Assert.Same(state, FeatureLibraryReducers.ReduceOutdatedLoaded(state, new([First])));
        Assert.Equal([Second], FeatureLibraryReducers.ReduceOutdatedLoaded(state, new([Second])).OutdatedSet);
    }

    [Fact]
    public void TheSameSession_GivesTheSameState_AndAnotherDoesNot()
    {
        FeatureSessionState state = FeatureSessionReducers.ReduceChanged(new(), new(true, true, false, false, true));

        Assert.Same(state, FeatureSessionReducers.ReduceChanged(state, new(true, true, false, false, true)));
        Assert.True(FeatureSessionReducers.ReduceChanged(state, new(true, true, true, false, true)).IsOffline);
    }

    [Fact]
    public void TheSamePlayer_GivesTheSameState_AndAnotherDoesNot()
    {
        QueueItem item = new(First, Second);
        PlayerSnapshot snapshot = PlayerSnapshot.Disabled with { Current = item, Position = TimeSpan.FromSeconds(3) };
        FeaturePlayerState state = FeaturePlayerReducers.ReduceChanged(new(), new(snapshot));

        Assert.Same(state, FeaturePlayerReducers.ReduceChanged(state, new(snapshot with { Current = new(First, Second) })));
        Assert.Equal(TimeSpan.FromSeconds(4), FeaturePlayerReducers.ReduceChanged(state, new(snapshot with { Position = TimeSpan.FromSeconds(4) })).Snapshot.Position);
    }

    [Fact]
    public void TheSameProgress_GivesTheSameState_AndOtherProgressDoesNot()
    {
        FeatureDownloadState state = FeatureDownloadReducers.ReduceChanged(new(), new(new(2, 1, 0, 10, null)));

        Assert.Same(state, FeatureDownloadReducers.ReduceChanged(state, new(new(2, 1, 0, 10, null))));
        Assert.Equal(2, FeatureDownloadReducers.ReduceChanged(state, new(new(2, 2, 0, 20, null))).Progress.Finished);
    }
}
