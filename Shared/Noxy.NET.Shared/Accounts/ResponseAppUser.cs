namespace Noxy.NET.Shared.Accounts;

/// <summary>Someone with a role in an app, or with data there.</summary>
public class ResponseAppUser
{
    public required Guid ID { get; init; }
    public required string Email { get; init; }

    /// <summary>Null when their role was taken away.</summary>
    public Guid? RoleID { get; init; }

    public string? RoleName { get; init; }
    public bool IsOwner { get; init; }
    public bool IsBanned { get; init; }
}
