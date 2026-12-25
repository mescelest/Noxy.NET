namespace Noxy.NET.Shared.Accounts;

public class ResponseAppRole
{
    public required Guid ID { get; init; }
    public required string Name { get; init; }

    /// <summary>The <see cref="AppRightEnum" /> flags.</summary>
    public int Rights { get; init; }

    public bool IsBuiltIn { get; init; }

    /// <summary>How many people have the role.</summary>
    public int UserCount { get; init; }

    /// <summary>The role a new sign-up gets.</summary>
    public bool IsDefault { get; init; }
}
