using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

// What the server allows, so a page can stop short of a refusal.
public class ResponseLyricsLimits : BaseResponse
{
    // The most songs that can be coupled to one set of lyrics by hand.
    public required int MaxLinkedSongs { get; init; }
}
