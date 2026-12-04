using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What a failed sign-up means for the screen, decided here so the Razor only follows the answer.
public static class SignUpFailure
{
    public static SignUpFailureEnum From(Exception exception)
    {
        if (exception is not ApiException apiException) return SignUpFailureEnum.Other;

        if (apiException.IsInviteRequired) return SignUpFailureEnum.NeedsInvite;
        if (apiException.IsInviteInvalid) return SignUpFailureEnum.InviteInvalid;
        if (apiException.IsSetupKeyInvalid) return SignUpFailureEnum.NeedsSetupKey;
        if (apiException.IsRegistrationClosed) return SignUpFailureEnum.Closed;
        if (apiException.IsAccountBanned) return SignUpFailureEnum.Banned;

        return SignUpFailureEnum.Other;
    }
}
