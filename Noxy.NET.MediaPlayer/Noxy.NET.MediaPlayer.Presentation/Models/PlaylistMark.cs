using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

public static class PlaylistMark
{
    // heldList is the media files of the playlist as this device knows them, null when it does not. A list that is not as long as the playlist is out of date and says nothing about all of it.
    public static PlaylistMarkEnum Of(bool isPlaying, int entryCount, IReadOnlyCollection<Guid>? heldList, IReadOnlyDictionary<Guid, FileSyncStateEnum> stateMap)
    {
        if (isPlaying) return PlaylistMarkEnum.Playing;
        if (heldList is null) return PlaylistMarkEnum.None;
        if (heldList.Any(x => stateMap.GetValueOrDefault(x) == FileSyncStateEnum.Downloading)) return PlaylistMarkEnum.Downloading;

        bool isAllHere = entryCount > 0 && heldList.Count == entryCount && heldList.All(x => stateMap.GetValueOrDefault(x) == FileSyncStateEnum.OnDevice);

        return isAllHere ? PlaylistMarkEnum.Downloaded : PlaylistMarkEnum.None;
    }
}
