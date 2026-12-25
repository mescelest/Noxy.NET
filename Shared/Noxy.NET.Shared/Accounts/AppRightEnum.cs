namespace Noxy.NET.Shared.Accounts;

/// <summary>What a role may do in its app, on the login server.</summary>
[Flags]
public enum AppRightEnum
{
    None = 0,
    Invite = 1,
    ManageUsers = 2,
    ManageRoles = 4,
    All = Invite | ManageUsers | ManageRoles
}
