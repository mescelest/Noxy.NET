using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Presentation.Attributes;

namespace Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

public class FormModelInvite
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    [DisplayText(nameof(PresentationTexts.FieldEmail))]
    public string Email { get; set; } = string.Empty;

    // One of the choices of the server; the dialog preselects the server's default.
    [DisplayText(nameof(PresentationTexts.FieldExpiry))]
    public int ExpiryMinutes { get; set; }
}
