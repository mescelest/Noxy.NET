using System.Text.Json.Serialization;

namespace Noxy.NET.Shared.Accounts;

public class ResponseAppSettings
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public required RegistrationModeEnum Mode { get; init; }

    public required Guid DefaultRoleID { get; init; }
}
