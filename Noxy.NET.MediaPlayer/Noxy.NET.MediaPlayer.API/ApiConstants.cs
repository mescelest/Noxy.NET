using Noxy.NET.MediaPlayer.Domain.Declarations;

namespace Noxy.NET.MediaPlayer.API;

public static class ApiConstants
{
    public const string RateLimitPolicyAuth = AccountApiConstants.RateLimitPolicyAuth;
    public const string RateLimitPolicyUpload = "upload";
    public const string RateLimitPolicyDownload = "download";

    // The extension of the problem details that names the error for the app.
    public const string ErrorCodeKey = AccountApiConstants.ErrorCodeKey;

    public const string ErrorCodeInviteRequired = AccountApiConstants.ErrorCodeInviteRequired;
    public const string ErrorCodeInviteInvalid = AccountApiConstants.ErrorCodeInviteInvalid;
    public const string ErrorCodeRegistrationClosed = AccountApiConstants.ErrorCodeRegistrationClosed;
    public const string ErrorCodeAccountBanned = AccountApiConstants.ErrorCodeAccountBanned;
    public const string ErrorCodeSetupKeyInvalid = AccountApiConstants.ErrorCodeSetupKeyInvalid;

    // A lyrics file is text; this is far more than any real one.
    public const int MaxLyricsFileBytes = LyricsLimit.MaxTextLength;
    public const int MaxLyricsFileCount = 50;
}
