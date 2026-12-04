using System.Net;
using Noxy.NET.MediaPlayer.Presentation.Declarations;

namespace Noxy.NET.MediaPlayer.Presentation.Exceptions;

public class ApiException(HttpStatusCode status, string title, TimeSpan? retryAfter = null, string? code = null) : Exception(title)
{
    public HttpStatusCode Status { get; } = status;
    public string Title { get; } = title;

    // How long the server asked the caller to wait before trying again (its Retry-After header); null when it did not say.
    public TimeSpan? RetryAfter { get; } = retryAfter;

    // The machine-readable code of the problem (see ApiErrorCodes); null when the server sent none.
    public string? Code { get; } = code;

    public bool IsInviteRequired => Code == ApiErrorCodes.InviteRequired;

    public bool IsInviteInvalid => Code == ApiErrorCodes.InviteInvalid;

    public bool IsSetupKeyInvalid => Code == ApiErrorCodes.SetupKeyInvalid;

    public bool IsRegistrationClosed => Code == ApiErrorCodes.RegistrationClosed;

    public bool IsAccountBanned => Code == ApiErrorCodes.AccountBanned;
}
