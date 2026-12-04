using System.Text.Json.Serialization;
using Noxy.NET.MediaPlayer.Domain.Abstractions;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseInvite : BaseResponse
{
    public required Guid ID { get; init; }
    public required string Email { get; init; }
    public required Guid CreatedByUserID { get; init; }
    public string? CreatedByEmail { get; init; }
    public required DateTime TimeCreated { get; init; }
    public required DateTime TimeExpires { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public required InviteStatusEnum Status { get; init; }

    public Guid? UsedByUserID { get; init; }
    public string? UsedByEmail { get; init; }
}
