using Noxy.NET.MediaPlayer.Domain.Declarations;

namespace Noxy.NET.MediaPlayer.API;

public static class ApiConstants
{
    public const string CorsPolicyName = "Noxy.NET-CORS-Policy";
    public const string RateLimitPolicyAuth = "auth";
    public const string RateLimitPolicyUpload = "upload";
    public const string RateLimitPolicyDownload = "download";

    // The extension of the problem details that names the error for the app.
    public const string ErrorCodeKey = "code";

    public const string ErrorCodeInviteRequired = "invite-required";
    public const string ErrorCodeInviteInvalid = "invite-invalid";
    public const string ErrorCodeRegistrationClosed = "registration-closed";
    public const string ErrorCodeAccountBanned = "account-banned";
    public const string ErrorCodeSetupKeyInvalid = "setup-key-invalid";

    // A lyrics file is text; this is far more than any real one.
    public const int MaxLyricsFileBytes = LyricsLimit.MaxTextLength;
    public const int MaxLyricsFileCount = 50;
}
