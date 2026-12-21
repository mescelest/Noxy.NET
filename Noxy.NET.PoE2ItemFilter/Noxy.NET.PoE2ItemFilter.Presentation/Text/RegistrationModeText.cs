using Noxy.NET.PoE2ItemFilter.Domain.Resources;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Text;

// The three ways the server can take new accounts, in the media player's words.
public static class RegistrationModeText
{
    public static string Title(RegistrationModeEnum mode)
    {
        return mode switch
        {
            RegistrationModeEnum.Closed => PresentationTexts.Closed,
            RegistrationModeEnum.InviteOnly => PresentationTexts.InviteOnly,
            RegistrationModeEnum.Open => PresentationTexts.Open,
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, DomainTexts.NotARegistrationMode)
        };
    }

    public static string Description(RegistrationModeEnum mode)
    {
        return mode switch
        {
            RegistrationModeEnum.Closed => PresentationTexts.NobodyCanSignUpAccountsThat,
            RegistrationModeEnum.InviteOnly => PresentationTexts.AValidInviteIsNeededTo,
            RegistrationModeEnum.Open => PresentationTexts.AnyoneWhoCanReachTheServer,
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, DomainTexts.NotARegistrationMode)
        };
    }
}
