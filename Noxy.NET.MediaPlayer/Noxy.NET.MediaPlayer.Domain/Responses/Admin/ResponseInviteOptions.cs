using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseInviteOptions : BaseResponse
{
    public required List<int> ExpiryMinutesList { get; init; }
    public required int DefaultMinutes { get; init; }
}
