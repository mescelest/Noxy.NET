using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Shared.Accounts;

public class RequestRedeemCode
{
    [Required]
    [MaxLength(128)]
    public string Code { get; set; } = string.Empty;
}
