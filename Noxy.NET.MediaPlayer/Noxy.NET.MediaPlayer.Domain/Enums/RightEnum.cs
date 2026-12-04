namespace Noxy.NET.MediaPlayer.Domain.Enums;

/// <summary>What a role can allow. The order is the order of the admin menu.</summary>
[Flags]
public enum RightEnum
{
    None = 0,

    /// <summary>Create and revoke invites.</summary>
    ManageInvites = 1,

    /// <summary>See the users and their roles, change the role of other users, and set the default role.</summary>
    ManageUsers = 2,

    /// <summary>See the roles, create and delete them, and change which rights each contains.</summary>
    ManageRoles = 4,

    /// <summary>Soft remove, restore and hard remove other users.</summary>
    RemoveUsers = 8
}
