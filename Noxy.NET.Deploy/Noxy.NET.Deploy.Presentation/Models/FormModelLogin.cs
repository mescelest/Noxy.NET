using System.ComponentModel.DataAnnotations;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Presentation.Models;

// A new login as the form edits it: the SSH user and the key file that logs in as it.
public class FormModelLogin
{
    [Required]
    public string User { get; set; } = string.Empty;

    [Required]
    public string KeyFile { get; set; } = string.Empty;

    public Login ToLogin() => new(User.Trim(), KeyFile.Trim());
}
