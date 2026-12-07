using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Remote;

// A live session as every device of the account sees it: what it plays and the devices in it.
public class ResponseSession : BaseResponse
{
    public required Guid SessionID { get; init; }
    public required string? Title { get; init; }
    public required string? Artist { get; init; }
    public required Guid? AlbumID { get; init; }
    public required bool IsPlaying { get; init; }

    // The devices in the session; IsActive marks the one that makes the sound.
    public required List<ResponseDevice> MemberList { get; init; }
}
