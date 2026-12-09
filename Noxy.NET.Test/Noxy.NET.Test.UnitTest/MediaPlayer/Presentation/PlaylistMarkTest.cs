using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class PlaylistMarkTest
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();

    private static PlaylistMarkEnum Of(bool isPlaying, int entryCount, List<Guid>? heldList, FileSyncStateEnum first, FileSyncStateEnum second)
    {
        return PlaylistMark.Of(isPlaying, entryCount, heldList, new Dictionary<Guid, FileSyncStateEnum> { [First] = first, [Second] = second });
    }

    [Theory]
    [InlineData(true, FileSyncStateEnum.Downloading, FileSyncStateEnum.OnDevice, PlaylistMarkEnum.Playing)]
    [InlineData(false, FileSyncStateEnum.Downloading, FileSyncStateEnum.OnDevice, PlaylistMarkEnum.Downloading)]
    [InlineData(false, FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice, PlaylistMarkEnum.Downloaded)]
    [InlineData(false, FileSyncStateEnum.OnDevice, FileSyncStateEnum.NotDownloaded, PlaylistMarkEnum.None)]
    [InlineData(false, FileSyncStateEnum.OnDevice, FileSyncStateEnum.Failed, PlaylistMarkEnum.None)]
    public void Of_ShowsTheFirstThatApplies(bool isPlaying, FileSyncStateEnum first, FileSyncStateEnum second, PlaylistMarkEnum expected)
    {
        Assert.Equal(expected, Of(isPlaying, 2, [First, Second], first, second));
    }

    [Fact]
    public void Of_WithSongsTheDeviceDoesNotKnow_OrNone_IsNothing()
    {
        Assert.Equal(PlaylistMarkEnum.None, Of(false, 2, null, FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice));
        Assert.Equal(PlaylistMarkEnum.None, Of(false, 3, [First, Second], FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice));
        Assert.Equal(PlaylistMarkEnum.None, Of(false, 0, [], FileSyncStateEnum.OnDevice, FileSyncStateEnum.OnDevice));
    }
}
