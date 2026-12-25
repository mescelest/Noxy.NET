namespace Noxy.NET.Shared.Accounts;

/// <summary>What the signed-in person may do in one app.</summary>
public class ResponseAccess
{
    public required string Email { get; init; }

    public string? RoleName { get; init; }

    /// <summary>The <see cref="AppRightEnum" /> flags.</summary>
    public int Rights { get; init; }

    public bool HasAccess { get; init; }
    public bool IsAdministrator { get; init; }
    public bool IsOwner { get; init; }

    /// <summary>A request for access is waiting to be answered.</summary>
    public bool IsRequested { get; init; }
}
