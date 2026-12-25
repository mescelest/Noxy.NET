namespace Noxy.NET.Shared.Accounts;

public class ResponseAccessRequest
{
    public required Guid UserID { get; init; }
    public required string Email { get; init; }
    public required DateTime TimeCreated { get; init; }
}
