namespace Noxy.NET.Accounts.Presentation.Models;

/// <summary>One tab: a new one that asks where to sign in, or one for a service.</summary>
public class AdminTab
{
    public Guid ID { get; init; } = Guid.CreateVersion7();

    /// <summary>What the strip shows; empty for a tab that has not signed in.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>The app's address on the login server.</summary>
    public string? Address { get; set; }

    public ISessionService? Session { get; set; }
    public AdminClient? Client { get; set; }
    public bool IsRestoring { get; set; }

    public bool IsSignedIn => Session?.IsSignedIn ?? false;

    /// <summary>A session is kept, but the server could not be reached.</summary>
    public bool IsOffline => !IsSignedIn && (Session?.HasSession ?? false);

    /// <summary>The login server itself, where the owner manages whole accounts.</summary>
    public bool IsAccounts => Address?.EndsWith(AccountsConstants.AccountsPath, StringComparison.Ordinal) ?? false;
}
