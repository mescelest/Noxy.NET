using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Attributes;

namespace Noxy.NET.MediaPlayer.Presentation.Models.FormModel;

public class FormModelRole
{
    [Required]
    [MaxLength(50)]
    [DisplayText(nameof(PresentationTexts.FieldName))]
    public string Name { get; set; } = string.Empty;

    public RightEnum Rights { get; set; }

    public bool Has(RightEnum right)
    {
        return Rights.HasFlag(right);
    }

    public void Set(RightEnum right, bool isOn)
    {
        Rights = isOn ? Rights | right : Rights & ~right;
    }
}
