using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseInviteCreated : BaseResponse
{
    public required Guid ID { get; init; }

    // The only time the code exists: only its hash is stored.
    public required string Code { get; init; }

    public required DateTime TimeExpires { get; init; }
}
