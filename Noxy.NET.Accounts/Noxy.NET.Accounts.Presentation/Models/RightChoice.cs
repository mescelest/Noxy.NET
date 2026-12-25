namespace Noxy.NET.Accounts.Presentation.Models;

public record RightChoice(AppRightEnum Right, string Text)
{
    public static readonly IReadOnlyList<RightChoice> List =
    [
        new(AppRightEnum.Invite, "Invite people"),
        new(AppRightEnum.ManageUsers, "Manage users"),
        new(AppRightEnum.ManageRoles, "Manage roles")
    ];
}
