using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

// One set of lyrics for the organiser list: no text.
public class ResponseLyrics : BaseResponse
{
    public required Guid ID { get; init; }
    public required string Title { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }

    // Whether the lines carry times, as against plain text.
    public required bool IsTimed { get; init; }

    // The songs coupled to these lyrics.
    public required int SongCount { get; init; }

    public required DateTime TimeModified { get; init; }
}
