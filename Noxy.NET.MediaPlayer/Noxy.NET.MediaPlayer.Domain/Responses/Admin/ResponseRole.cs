using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseRole : BaseResponse
{
    public required Guid ID { get; init; }
    public required string Name { get; init; }

    // The RightEnum flags as a number.
    public required int Rights { get; init; }

    public required int UserCount { get; init; }
}
