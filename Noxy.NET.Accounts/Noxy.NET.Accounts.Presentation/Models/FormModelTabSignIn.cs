using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Accounts.Presentation.Models;

public class FormModelTabSignIn
{
    [Required]
    [DisplayName("Service address")]
    public string Address { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [DisplayName("Email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    [DisplayName("Password")]
    public string Password { get; set; } = string.Empty;
}
