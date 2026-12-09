using System.ComponentModel;
using Noxy.NET.MediaPlayer.AndroidApp.Resources;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// What a tab of the administration is called, on the tab and in the header.
public static class AdminSectionText
{
    public static string Of(AdminSectionEnum section)
    {
        return section switch
        {
            AdminSectionEnum.Users => AndroidTexts.AdminUsers,
            AdminSectionEnum.Roles => AndroidTexts.AdminRoles,
            AdminSectionEnum.Settings => AndroidTexts.AdminServer,
            _ => throw new InvalidEnumArgumentException(nameof(section), (int)section, typeof(AdminSectionEnum))
        };
    }
}
