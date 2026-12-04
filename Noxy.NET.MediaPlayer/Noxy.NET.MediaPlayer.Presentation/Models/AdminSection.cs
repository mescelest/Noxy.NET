using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// Which menu points of the admin page a user may see, and how a menu point is named in the address. The server enforces the rights; this only hides what the user cannot use.
public static class AdminSection
{
    private const string UsersSegment = "users";
    private const string RolesSegment = "roles";
    private const string RegistrationSegment = "registration";

    // In the order of the menu. A point never shows without its right: Users for managing or removing users, Roles for managing roles, Registration for the super admin alone.
    public static List<AdminSectionEnum> ListFor(RightSet rights)
    {
        List<AdminSectionEnum> list = [];
        if (rights.Has(RightEnum.ManageUsers) || rights.Has(RightEnum.RemoveUsers)) list.Add(AdminSectionEnum.Users);
        if (rights.Has(RightEnum.ManageRoles)) list.Add(AdminSectionEnum.Roles);
        if (rights.IsSuperAdmin) list.Add(AdminSectionEnum.Registration);

        return list;
    }

    // The point the page opens on; null when the user has none.
    public static AdminSectionEnum? FirstFor(RightSet rights)
    {
        List<AdminSectionEnum> list = ListFor(rights);

        return list.Count == 0 ? null : list[0];
    }

    public static string SegmentOf(AdminSectionEnum section)
    {
        return section switch
        {
            AdminSectionEnum.Users => UsersSegment,
            AdminSectionEnum.Roles => RolesSegment,
            AdminSectionEnum.Registration => RegistrationSegment,
            _ => throw new InvalidEnumArgumentException(nameof(section), (int)section, typeof(AdminSectionEnum))
        };
    }

    // The menu point an address segment names; null for a segment that names none.
    public static AdminSectionEnum? FromSegment(string? segment)
    {
        return segment switch
        {
            UsersSegment => AdminSectionEnum.Users,
            RolesSegment => AdminSectionEnum.Roles,
            RegistrationSegment => AdminSectionEnum.Registration,
            _ => null
        };
    }
}
