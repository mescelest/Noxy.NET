using Fluxor;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Rights;

[FeatureState]
public record FeatureRightsState
{
    public bool CanInvite { get; init; }

    // Named by the server's configuration on the login server: may change the server's own settings.
    public bool IsAdministrator { get; init; }

    public string Email { get; init; } = string.Empty;

    // Null when the user has no role.
    public string? RoleName { get; init; }

    // The rights were read at least once since the user signed in.
    public bool IsLoaded { get; init; }

    // Why the last read failed; null while it has not, and after one worked.
    public string? LoadMessage { get; init; }

    public bool ShowInviteButton => CanInvite;
}
