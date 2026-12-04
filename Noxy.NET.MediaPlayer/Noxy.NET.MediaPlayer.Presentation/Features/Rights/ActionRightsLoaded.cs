using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

public record ActionRightsLoaded(RightSet Rights, string Email, string? RoleName, RegistrationModeEnum Mode);
