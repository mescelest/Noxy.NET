using Noxy.NET.MediaPlayer.Domain.Abstractions;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

// What became of one uploaded file.
public class ResponseLyricsUpload : BaseResponse
{
    public required string FileName { get; init; }
    public required LyricsUploadOutcomeEnum Outcome { get; init; }

    // The new lyrics when the outcome is Created.
    public ResponseLyrics? Lyrics { get; init; }
}
