using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Presentation.Attributes;

namespace Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

// The one field of the dialog that asks for an invite code or for the setup key.
public class FormModelInviteCode
{
    [Required]
    [DisplayText(nameof(PresentationTexts.FieldCode))]
    public string Code { get; set; } = string.Empty;
}
