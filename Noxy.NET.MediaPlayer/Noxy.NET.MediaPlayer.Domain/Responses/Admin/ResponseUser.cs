using System.Text.Json.Serialization;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Abstractions;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseUser : BaseResponse
{
    public required Guid ID { get; init; }
    public required string Email { get; init; }
    public Guid? RoleID { get; init; }
    public string? RoleName { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public required UserStateEnum State { get; init; }

    public DateTime? TimeRemoved { get; init; }

    // When a soft removed account is hard removed by itself.
    public DateTime? TimeSoftRemoveEnds { get; init; }

    public Guid? InvitedByUserID { get; init; }
    public string? InvitedByEmail { get; init; }
    public required bool IsAdministrator { get; init; }
}
