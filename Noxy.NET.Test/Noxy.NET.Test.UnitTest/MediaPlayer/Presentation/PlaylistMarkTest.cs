using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class PlaylistMarkTest
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();

    private static PlaylistMarkEnum Of(int entryCount, List<Guid>? heldList, FileSyncStateEnum first, FileSyncStateEnum second)
    {
        return PlaylistMark.Of(entryCount, heldList, new Dictionary<Guid, FileSyncStateEnum> { [First] = first, [Second] = second });
    }

    [Theory]
    [InlineData(FileSyncStateEnum.Downloading, FileSyncStateEnum.OnDevice, PlaylistMarkEnum.Downloading)]
    [InlineData(FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice, PlaylistMarkEnum.Downloaded)]
    [InlineData(FileSyncStateEnum.OnDevice, FileSyncStateEnum.NotDownloaded, PlaylistMarkEnum.None)]
    [InlineData(FileSyncStateEnum.OnDevice, FileSyncStateEnum.Failed, PlaylistMarkEnum.None)]
    public void Of_ShowsTheFirstThatApplies(FileSyncStateEnum first, FileSyncStateEnum second, PlaylistMarkEnum expected)
    {
        Assert.Equal(expected, Of(2, [First, Second], first, second));
    }

    [Fact]
    public void Of_WithSongsTheDeviceDoesNotKnow_OrNone_IsNothing()
    {
        Assert.Equal(PlaylistMarkEnum.None, Of(2, null, FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice));
        Assert.Equal(PlaylistMarkEnum.None, Of(3, [First, Second], FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice));
        Assert.Equal(PlaylistMarkEnum.None, Of(0, [], FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice));
    }
}
