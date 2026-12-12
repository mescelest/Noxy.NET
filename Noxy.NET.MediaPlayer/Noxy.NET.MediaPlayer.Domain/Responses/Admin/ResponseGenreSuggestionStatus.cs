using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseGenreSuggestionStatus : BaseResponse
{
    // The server config has what the source needs.
    public required bool IsAvailable { get; init; }

    // Available, and an administrator has turned it on.
    public required bool IsEnabled { get; init; }
}
