using System.Text.Json.Serialization;

namespace Noxy.NET.Shared.Accounts;

public class RequestAppSettings
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RegistrationModeEnum Mode { get; set; }

    public Guid DefaultRoleID { get; set; }
}
