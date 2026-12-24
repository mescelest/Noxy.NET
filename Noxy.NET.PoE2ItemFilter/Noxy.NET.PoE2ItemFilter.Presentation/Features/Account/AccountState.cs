using Fluxor;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;

[FeatureState]
public sealed record AccountState
{
    public string Address { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool IsSignedIn { get; init; }
    public bool IsLinked { get; init; }
    public bool IsBusy { get; init; }

    // Set while an invite is being made, which includes sending its mail.
    public bool IsInviting { get; init; }

    // Why the last thing asked of the account did not happen.
    public string? Problem { get; init; }

    // Why the library is not all on the server.
    public string? SyncProblem { get; init; }

    // Set while the first sign-in waits for the user to choose what happens to the two libraries.
    public LibraryCounts? Link { get; init; }

    // Only the server's owner has these.
    public AccountOwner? Owner { get; init; }
}
