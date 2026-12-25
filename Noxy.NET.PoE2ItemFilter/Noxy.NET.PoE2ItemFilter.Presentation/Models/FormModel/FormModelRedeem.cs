using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.PoE2ItemFilter.Presentation.Models.FormModel;

public class FormModelRedeem
{
    [Required]
    public string Code { get; set; } = string.Empty;
}
