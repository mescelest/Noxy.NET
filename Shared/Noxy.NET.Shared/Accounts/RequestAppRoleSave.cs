using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Accounts;

public class RequestAppRoleSave
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public int Rights { get; set; }
}
