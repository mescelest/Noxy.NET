using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

// The administrator saved a new registration mode: the state takes it at once, without reading everything again.
public record ActionRightsModeChanged(RegistrationModeEnum Mode);
