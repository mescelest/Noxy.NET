namespace Noxy.NET.MediaPlayer.Presentation.Enums;

// What a failed sign-up (by email or with Google) asks of the user.
public enum SignUpFailureEnum
{
    // An invite code is needed first.
    NeedsInvite,

    // The code that was sent is not valid. The server does not say why (wrong, used, expired, revoked or for another email).
    InviteInvalid,

    // The setup key of the server is missing or wrong.
    NeedsSetupKey,

    // Nobody can sign up now.
    Closed,

    // The account was removed and cannot be used again.
    Banned,

    // Anything else: shown as the message of the failure.
    Other
}
