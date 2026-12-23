using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Client;

// The one field of the dialog that asks for an invite code or for the setup key.
public class FormModelInviteCode
{
    [Required]
    [ResourceDisplayName(typeof(ClientTexts), nameof(ClientTexts.FieldCode))]
    public string Code { get; set; } = string.Empty;
}
