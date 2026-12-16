namespace Noxy.NET.Shared.Accounts;

public class ResponseInviteCreated
{
    public required Guid ID { get; init; }

    // The only time the code exists: only its hash is stored.
    public required string Code { get; init; }

    public required DateTime TimeExpires { get; init; }
}
