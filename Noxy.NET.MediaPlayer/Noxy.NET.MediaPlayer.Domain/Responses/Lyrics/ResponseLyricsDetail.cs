using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

// The lines of one set of lyrics, in time order, for the viewer.
public class ResponseLyricsDetail : BaseResponse
{
    public required Guid ID { get; init; }
    public required string Title { get; init; }
    public string? Artist { get; init; }
    public string? Album { get; init; }
    public required bool IsTimed { get; init; }
    public required List<ResponseLyricsLine> LineList { get; init; }
}
