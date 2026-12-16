using System.Text.Json.Serialization;

namespace Noxy.NET.Shared.Accounts;

public class ResponseRegistrationMode
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public required RegistrationModeEnum Mode { get; init; }
}
