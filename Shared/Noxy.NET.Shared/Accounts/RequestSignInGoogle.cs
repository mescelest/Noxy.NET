using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Accounts;

public class RequestSignInGoogle
{
    // The ID token (a JWT) the client got from Google. Typically 1-2 KB.
    [Required]
    [MaxLength(4096)]
    public string IdToken { get; set; } = string.Empty;

    // Needed when the sign-in would create an account in Invite-only mode.
    [MaxLength(128)]
    public string? InviteCode { get; set; }

    // Set by an app without sign-up (Noxy Admin): only the owner's account may then be created.
    public bool IsSignInOnly { get; set; }
}
