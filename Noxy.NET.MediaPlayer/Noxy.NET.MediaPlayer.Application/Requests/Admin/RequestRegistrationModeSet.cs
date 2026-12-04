using System.Text.Json.Serialization;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;
using Noxy.NET.MediaPlayer.Domain.Enums;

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
