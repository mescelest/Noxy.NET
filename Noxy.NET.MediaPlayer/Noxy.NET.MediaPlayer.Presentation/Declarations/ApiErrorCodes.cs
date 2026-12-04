namespace Noxy.NET.MediaPlayer.Presentation.Declarations;

// The machine-readable error codes the server adds to a problem response (the "code" member); they are the same words the server uses.
public static class ApiErrorCodes
{
    public const string InviteRequired = "invite-required";
    public const string InviteInvalid = "invite-invalid";
    public const string RegistrationClosed = "registration-closed";
    public const string AccountBanned = "account-banned";
    public const string SetupKeyInvalid = "setup-key-invalid";
}
