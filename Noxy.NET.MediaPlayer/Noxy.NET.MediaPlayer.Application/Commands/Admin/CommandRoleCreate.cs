using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandRoleCreate(Guid UserID, string Name, int Rights) : ICommand<ResponseRole>;
