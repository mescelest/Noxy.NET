using Fluxor;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

[FeatureState]
public record FeatureRightsState
{
    public RightSet Rights { get; init; } = RightSet.None;

    public string Email { get; init; } = string.Empty;

    // Null when the user has no role (and for an administrator, whose role is ignored).
    public string? RoleName { get; init; }

    // The registration mode last read from the server. Closed until it is read, so nothing shows too early.
    public RegistrationModeEnum Mode { get; init; } = RegistrationModeEnum.Closed;

    // The rights were read from the server at least once since the user signed in.
    public bool IsLoaded { get; init; }

    // Why the last read failed; null while it has not, and after one worked.
    public string? LoadMessage { get; init; }

    public bool IsAdministrator => Rights.IsAdministrator;

    public bool ShowAdminButton => Rights.HasPanelRight;

    // Invites are only needed in Invite-only mode, so the button only shows then.
    public bool ShowInviteButton => Rights.CanInvite && Mode == RegistrationModeEnum.InviteOnly;
}
