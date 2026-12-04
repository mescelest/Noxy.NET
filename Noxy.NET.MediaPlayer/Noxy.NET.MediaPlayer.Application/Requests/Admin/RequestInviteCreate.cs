using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;

namespace Noxy.NET.MediaPlayer.Application.Requests.Admin;

public class RequestInviteCreate
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; }

    public CommandInviteCreate ToCommand(Guid userID)
    {
        return new(userID, Email, ExpiryMinutes);
    }
}
