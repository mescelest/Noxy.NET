namespace Noxy.NET.Shared.Server;

public static class AccountApiConstants
{
    public const string RateLimitPolicyAuth = "auth";

    // What a service and the login server prove themselves to each other with.
    public const string HeaderAppSecret = "X-App-Secret";

    public const string ErrorCodeNoAccess = "NoAccess";

    // The extension of the problem details that names the error for the app.
    public const string ErrorCodeKey = "code";

    public const string ErrorCodeInviteRequired = "invite-required";
    public const string ErrorCodeInviteInvalid = "invite-invalid";
    public const string ErrorCodeRegistrationClosed = "registration-closed";
    public const string ErrorCodeAccountBanned = "account-banned";
    public const string ErrorCodeSetupKeyInvalid = "setup-key-invalid";
}
