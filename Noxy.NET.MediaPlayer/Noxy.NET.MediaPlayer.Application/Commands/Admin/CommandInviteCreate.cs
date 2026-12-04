using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandInviteCreate(Guid UserID, string Email, int ExpiryMinutes) : ICommand<ResponseInviteCreated>;
