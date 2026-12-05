using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseMyRights : BaseResponse
{
    // The RightEnum flags as a number.
    public required int Rights { get; init; }

    public required bool IsAdministrator { get; init; }

    public required string Email { get; init; }

    public string? RoleName { get; init; }
}
