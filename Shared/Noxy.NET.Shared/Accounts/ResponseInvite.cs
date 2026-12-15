using System.Text.Json.Serialization;

namespace Noxy.NET.Accounts;

public class ResponseInvite
{
    public required Guid ID { get; init; }
    public required string Email { get; init; }
    public required DateTime TimeCreated { get; init; }
    public required DateTime TimeExpires { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public required InviteStatusEnum Status { get; init; }

    public Guid? UsedByUserID { get; init; }
    public string? UsedByEmail { get; init; }
}
