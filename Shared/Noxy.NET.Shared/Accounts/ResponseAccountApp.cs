namespace Noxy.NET.Shared.Accounts;

/// <summary>An app the account has been in.</summary>
public class ResponseAccountApp
{
    public required string AppKey { get; init; }

    /// <summary>Null when their role was taken away.</summary>
    public string? RoleName { get; init; }
}
