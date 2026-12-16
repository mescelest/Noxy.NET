using System.Text.Json.Serialization;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;

namespace Noxy.NET.MediaPlayer.Application.Requests.Admin;

public class RequestRegistrationModeSet
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RegistrationModeEnum Mode { get; set; }

    public CommandRegistrationModeSet ToCommand()
    {
        return new(Mode);
    }
}
