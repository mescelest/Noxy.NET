namespace Noxy.NET.Shared.Accounts;

/// <summary>An account on the login server, as the owner sees it.</summary>
public class ResponseAccount
{
    public required Guid ID { get; init; }
    public required string Email { get; init; }
    public bool IsBanned { get; init; }
    public bool IsOwner { get; init; }
    public required List<ResponseAccountApp> AppList { get; init; }
}
