namespace Noxy.NET.Accounts.Presentation.Models;

public static class AdminSections
{
    /// <summary>The menu points the person may see, in menu order.</summary>
    public static List<AdminSectionEnum> For(ResponseAccess access, bool isAccountsTab)
    {
        if (isAccountsTab) return access.IsOwner ? [AdminSectionEnum.Accounts] : [];

        AppRightEnum rights = (AppRightEnum)access.Rights;
        List<AdminSectionEnum> sections = [];
        if (rights.HasFlag(AppRightEnum.ManageUsers)) sections.Add(AdminSectionEnum.Users);
        if ((rights & (AppRightEnum.ManageUsers | AppRightEnum.ManageRoles)) != 0) sections.Add(AdminSectionEnum.Roles);
        if (access.IsAdministrator) sections.Add(AdminSectionEnum.Settings);

        return sections;
    }
}
