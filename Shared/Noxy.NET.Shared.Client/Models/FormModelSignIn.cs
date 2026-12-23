using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Client;

public class FormModelSignIn
{
    [Required]
    [EmailAddress]
    [ResourceDisplayName(typeof(ClientTexts), nameof(ClientTexts.FieldEmail))]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    [ResourceDisplayName(typeof(ClientTexts), nameof(ClientTexts.FieldPassword))]
    public string Password { get; set; } = string.Empty;
}
