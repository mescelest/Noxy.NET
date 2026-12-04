using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseDefaultRole : BaseResponse
{
    public Guid? RoleID { get; init; }
}
