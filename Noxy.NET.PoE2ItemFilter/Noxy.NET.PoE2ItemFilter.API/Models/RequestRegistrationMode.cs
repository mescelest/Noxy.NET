using System.Text.Json.Serialization;

namespace Noxy.NET.PoE2ItemFilter.API.Models;

public class RequestRegistrationMode
{
    [JsonRequired]
    [JsonConverter(typeof(JsonStringEnumConverter<RegistrationModeEnum>))]
    public RegistrationModeEnum Mode { get; set; }
}
