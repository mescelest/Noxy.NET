using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandRoleUpdate(Guid UserID, Guid ID, string Name, int Rights) : ICommand<ResponseRole>;
