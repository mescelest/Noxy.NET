using System.ComponentModel.DataAnnotations;

namespace Noxy.NET.Deploy.Presentation.Models;

public class FormModelPassword
{
    [Required]
    public string Password { get; set; } = string.Empty;
}
