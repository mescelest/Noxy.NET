using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models.FormModel;

public class FormModelInvite
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; }
}
