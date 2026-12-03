using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What a save of the song page did: the parts that failed, in the order they ran, and the first thing that was thrown.
public record SongSaveResult(List<SongSavePartEnum> FailedList, Exception? FirstException)
{
    public bool IsSuccess => FailedList.Count == 0;
}
