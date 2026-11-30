using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

public class ResponseLyricsLine : BaseResponse
{
    // Seconds from the start of the song; null when the line is not timed.
    public double? StartSeconds { get; init; }

    public required string Text { get; init; }
}
