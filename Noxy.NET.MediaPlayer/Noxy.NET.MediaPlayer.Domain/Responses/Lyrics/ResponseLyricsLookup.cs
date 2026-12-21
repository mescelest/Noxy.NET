using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

// One match of the online lyrics source, text included, for the dialog that lets the user pick one.
public class ResponseLyricsLookup : BaseResponse
{
    public required string Title { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }
    public required int DurationSeconds { get; init; }

    // Whether the text is timed (LRC), as against plain.
    public required bool IsTimed { get; init; }

    // The synced text when the source has it, else the plain text.
    public required string Text { get; init; }
}
