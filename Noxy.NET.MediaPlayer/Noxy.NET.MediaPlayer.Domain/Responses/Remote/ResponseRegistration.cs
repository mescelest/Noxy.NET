using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Remote;

// What registering a device answers. The queue and the state of the session the device is still in are part of it: a push sent ahead of the answer can be handled after it, and would then replace what the device did since.
public class ResponseRegistration : BaseResponse
{
    public required List<ResponseSession> SessionList { get; init; }

    // Both are null when the device is in no session.
    public required ResponseQueue? Queue { get; init; }
    public required ResponsePlayerState? State { get; init; }
}
