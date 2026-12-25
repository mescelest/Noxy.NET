namespace Noxy.NET.Shared.Accounts;

/// <summary>What the login server tells a service about a token. With <see cref="IsValid" /> false nothing else is filled.</summary>
public class ResponseTokenCheck
{
    public bool IsValid { get; init; }
    public Guid UserID { get; init; }
    public string Email { get; init; } = string.Empty;
    public bool HasAccess { get; init; }

    /// <summary>The <see cref="AppRightEnum" /> flags.</summary>
    public int Rights { get; init; }

    public bool IsAdministrator { get; init; }
}
