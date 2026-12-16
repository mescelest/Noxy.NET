using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Accounts;

public class RequestSignUp
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(16), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    // Needed in Invite-only mode.
    [MaxLength(128)]
    public string? InviteCode { get; set; }

    // Needed when an owner signs up with a password.
    [MaxLength(128)]
    public string? SetupKey { get; set; }
}
