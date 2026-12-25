using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Accounts;

public class RequestUserAdd
{
    [Required]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public Guid RoleID { get; set; }
}
