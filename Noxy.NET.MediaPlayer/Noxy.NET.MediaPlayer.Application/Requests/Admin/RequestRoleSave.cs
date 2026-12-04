using System.ComponentModel.DataAnnotations;
using Noxy.NET.MediaPlayer.Application.Commands.Admin;

namespace Noxy.NET.MediaPlayer.Application.Requests.Admin;

public class RequestRoleSave
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    // The RightEnum flags as a number.
    public int Rights { get; set; }

    public CommandRoleCreate ToCreateCommand(Guid userID)
    {
        return new(userID, Name, Rights);
    }

    public CommandRoleUpdate ToUpdateCommand(Guid userID, Guid id)
    {
        return new(userID, id, Name, Rights);
    }
}
