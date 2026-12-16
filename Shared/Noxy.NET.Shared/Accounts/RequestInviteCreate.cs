using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Accounts;

public class RequestInviteCreate
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; }
}
