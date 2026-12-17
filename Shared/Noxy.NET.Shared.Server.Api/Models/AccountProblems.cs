using Microsoft.AspNetCore.Http;

namespace Noxy.NET.Shared.Server.Models;

public static class AccountProblems
{
    /// <summary>The answer for an account or invite error; null for any other exception.</summary>
    public static ApiError? Map(Exception exception)
    {
        return exception switch
        {
            EmailAlreadyInUseException => new(StatusCodes.Status409Conflict, "The email is already in use."),
            AuthenticationFailedException => new(StatusCodes.Status401Unauthorized, "Invalid credentials."),
            InviteRequiredException => new(StatusCodes.Status403Forbidden, "An invite is needed to sign up.", AccountApiConstants.ErrorCodeInviteRequired),
            InvalidInviteException => new(StatusCodes.Status403Forbidden, "The invite is not valid.", AccountApiConstants.ErrorCodeInviteInvalid),
            RegistrationClosedException => new(StatusCodes.Status403Forbidden, "Registration is closed.", AccountApiConstants.ErrorCodeRegistrationClosed),
            AccountBannedException => new(StatusCodes.Status403Forbidden, "This account cannot be used.", AccountApiConstants.ErrorCodeAccountBanned),
            SetupKeyRequiredException => new(StatusCodes.Status403Forbidden, "The setup key is missing or wrong.", AccountApiConstants.ErrorCodeSetupKeyInvalid),
            InviteNotFoundException => new(StatusCodes.Status404NotFound, "The invite was not found."),
            InvalidInviteExpiryException => new(StatusCodes.Status400BadRequest, "The expiry is not one of the allowed choices."),
            GoogleLoginNotConfiguredException => new(StatusCodes.Status503ServiceUnavailable, "Google login is not configured."),
            _ => null
        };
    }
}
