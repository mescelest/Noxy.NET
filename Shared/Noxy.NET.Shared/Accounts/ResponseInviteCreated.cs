namespace Noxy.NET.Shared.Accounts;

public class ResponseInviteCreated
{
    public required Guid ID { get; init; }

    // The only time the code exists: only its hash is stored.
    public required string Code { get; init; }

    public required DateTime TimeExpires { get; init; }

    /// <summary>The address the invite is for, as the server keeps it.</summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>The address already had an account and was let in at once, so there is no code. Only the login server does this.</summary>
    public bool IsGranted { get; init; }

    /// <summary>Whether the code was mailed to that address.</summary>
    public MailOutcomeEnum Mail { get; init; }
}
