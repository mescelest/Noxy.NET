using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The three ways the server can take new accounts, with the words the admin page uses for them.
public static class RegistrationModeChoice
{
    // The safe default first: Closed, then Invite only, then Open.
    public static List<(RegistrationModeEnum Mode, string Title, string Description)> ListAll()
    {
        return
        [
            (RegistrationModeEnum.Closed, PresentationTexts.RegistrationModeClosedTitle, PresentationTexts.RegistrationModeClosedDescription),
            (RegistrationModeEnum.InviteOnly, PresentationTexts.RegistrationModeInviteOnlyTitle, PresentationTexts.RegistrationModeInviteOnlyDescription),
            (RegistrationModeEnum.Open, PresentationTexts.RegistrationModeOpenTitle, PresentationTexts.RegistrationModeOpenDescription)
        ];
    }
}
