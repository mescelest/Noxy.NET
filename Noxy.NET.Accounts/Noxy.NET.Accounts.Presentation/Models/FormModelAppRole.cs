using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Accounts.Presentation.Models;

public class FormModelAppRole
{
    [Required]
    [MaxLength(50)]
    [DisplayName("Name")]
    public string Name { get; set; } = string.Empty;

    public AppRightEnum Rights { get; set; }

    public bool Has(AppRightEnum right) => Rights.HasFlag(right);

    public void Set(AppRightEnum right, bool value) => Rights = value ? Rights | right : Rights & ~right;
}
