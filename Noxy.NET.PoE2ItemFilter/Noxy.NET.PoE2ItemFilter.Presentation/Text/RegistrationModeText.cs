namespace Noxy.NET.PoE2ItemFilter.Presentation.Text;

// The three ways the server can take new accounts, in the media player's words.
public static class RegistrationModeText
{
    public static string Title(RegistrationModeEnum mode)
    {
        return mode switch
        {
            RegistrationModeEnum.Closed => "Closed",
            RegistrationModeEnum.InviteOnly => "Invite only",
            RegistrationModeEnum.Open => "Open",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not a registration mode.")
        };
    }

    public static string Description(RegistrationModeEnum mode)
    {
        return mode switch
        {
            RegistrationModeEnum.Closed => "Nobody can sign up. Accounts that exist keep working.",
            RegistrationModeEnum.InviteOnly => "A valid invite is needed to sign up.",
            RegistrationModeEnum.Open => "Anyone who can reach the server can sign up.",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not a registration mode.")
        };
    }
}
