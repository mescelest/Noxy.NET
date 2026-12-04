using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface ISessionService
{
    bool IsSignedIn { get; }

    // Signed in, or a session is stored and only the server could not be reached (the user is not sent to the sign-in screen).
    bool HasSession { get; }

    // Raised when the user becomes signed in or signed out, not on a silent refresh.
    event Action? Changed;

    Task SignUp(string email, string password, string? inviteCode = null, string? setupKey = null);

    Task SignIn(string email, string password);

    // False when the user closed the sign-in or denied access: nothing has changed then.
    // With an invite code, the Google ID token of the previous attempt is used again, so the user does not pick the Google account twice. The token is kept in memory only, and dropped when the sign-in succeeds, fails for another reason, or is discarded.
    Task<bool> SignInWithGoogle(string? inviteCode = null, CancellationToken cancellationToken = default);

    // Drops the Google ID token kept for an invite code: the user closed the code dialog, so no account is created.
    void DiscardGoogleSignIn();

    // Signs in silently from the stored refresh token. NoSession when there is none, Rejected when the server refused it (it is then cleared), Offline when the server could not be reached (it is then kept and HasSession is true).
    Task<RestoreResultEnum> TryRestore();

    Task SignOut();

    // How the user signed in on this device; null when it is not known (a session from before it was kept).
    Task<SignInMethodEnum?> GetSignInMethod();

    // Null when signed out. Refreshes first when the token expires within the margin.
    Task<string?> GetAccessToken();

    // One refresh, shared by callers that arrive at the same time. False when the server rejected it and the user was signed out; a network failure propagates.
    Task<bool> Refresh();
}
