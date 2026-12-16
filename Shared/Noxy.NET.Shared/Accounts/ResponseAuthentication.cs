namespace Noxy.NET.Shared.Accounts;

public class ResponseAuthentication
{
    public required string AccessToken { get; init; }
    public required string RefreshToken { get; init; }
}
