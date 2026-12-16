namespace Noxy.NET.Shared.Server.Interfaces;

public interface IGoogleTokenService
{
    // Throws AuthenticationFailedException for any invalid token, and GoogleLoginNotConfiguredException if no client ID is set.
    Task<GoogleIdentity> Validate(string idToken);
}
