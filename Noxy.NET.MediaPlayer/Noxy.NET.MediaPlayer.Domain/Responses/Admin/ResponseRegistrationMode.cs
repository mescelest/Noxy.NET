using System.Text.Json.Serialization;
using Noxy.NET.MediaPlayer.Domain.Abstractions;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Responses.Admin;

public class ResponseRegistrationMode : BaseResponse
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public required RegistrationModeEnum Mode { get; init; }
}
