using Noxy.NET.MediaPlayer.Domain.Abstractions.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Domain.Entities;

/// <summary>
///     A person who can sign in. A user either has a local password, or signs in through an external provider (Google).
/// </summary>
public class EntityUser : BaseEntity
{
    public required string Email { get; set; }
    public bool IsEmailVerified { get; set; }

    /// <summary>Hash produced by the password hasher. Null for users who only sign in externally.</summary>
    public string? PasswordHash { get; set; }

    public List<EntityExternalLogin> ExternalLoginList { get; set; } = [];

    /// <summary>The role the user holds; null for none. Ignored for administrators, who hold every right.</summary>
    public Guid? RoleID { get; set; }

    public UserStateEnum State { get; set; } = UserStateEnum.Active;

    /// <summary>When the user was soft removed; null while active.</summary>
    public DateTime? TimeRemoved { get; set; }

    /// <summary>The invite the account was created with; null when it was created without one.</summary>
    public Guid? InviteID { get; set; }
}
