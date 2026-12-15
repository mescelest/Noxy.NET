using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models.FormModel;

// The server checks the rest, such as how long a new password must be, and says what is wrong.
public class FormModelAccount
{
    [Required]
    public string Address { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public bool IsNew { get; set; }

    public string? InviteCode { get; set; }

    public string? SetupKey { get; set; }
}
