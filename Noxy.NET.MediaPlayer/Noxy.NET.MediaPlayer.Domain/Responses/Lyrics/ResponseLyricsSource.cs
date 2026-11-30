using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

// One set of lyrics as it is stored, text included: what the editor opens and what an export is made from.
public class ResponseLyricsSource : BaseResponse
{
    public required Guid ID { get; init; }
    public required string Title { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }
    public required bool IsTimed { get; init; }

    // The text as it was uploaded or last saved: LRC text with its headers when it is timed, else plain text.
    public required string Text { get; init; }
}
