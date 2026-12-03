using Noxy.NET.MediaPlayer.Domain.Declarations;

namespace Noxy.NET.MediaPlayer.API;

public static class ApiConstants
{
    public const string CorsPolicyName = "Noxy.NET-CORS-Policy";
    public const string RateLimitPolicyAuth = "auth";
    public const string RateLimitPolicyUpload = "upload";
    public const string RateLimitPolicyDownload = "download";

    // A lyrics file is text; this is far more than any real one.
    public const int MaxLyricsFileBytes = LyricsLimit.MaxTextLength;
    public const int MaxLyricsFileCount = 50;
}
