using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the Continue card shows: the media file the saved queue stopped at and where in it.
public record ContinueInfo(string? Title, string? Artist, double PositionSeconds, Guid? AlbumID, TimeSpan? Duration)
{
    // Where it stopped and, when the length is known, how long the song is: "2:14 / 3:48".
    public string TimeText => Duration is null ? PositionText : $"{PositionText} / {Duration.ToDurationText()}";

    private string PositionText => ((TimeSpan?)TimeSpan.FromSeconds(Math.Max(0, PositionSeconds))).ToDurationText();
}
