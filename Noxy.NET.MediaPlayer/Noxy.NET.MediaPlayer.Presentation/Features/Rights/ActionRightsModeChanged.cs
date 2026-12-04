using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

// The super admin saved a new registration mode: the state takes it at once, without reading everything again.
public record ActionRightsModeChanged(RegistrationModeEnum Mode);
