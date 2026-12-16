using System.Text.Json.Serialization;
using Noxy.NET.Shared.Accounts;

namespace Noxy.NET.PoE2ItemFilter.API.Models;

public class RequestRegistrationMode
{
    [JsonRequired]
    [JsonConverter(typeof(JsonStringEnumConverter<RegistrationModeEnum>))]
    public RegistrationModeEnum Mode { get; set; }
}
