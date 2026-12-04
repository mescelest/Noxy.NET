using Mediator;

namespace Noxy.NET.MediaPlayer.Application.Commands.Admin;

public record CommandInviteRevoke(Guid ID) : ICommand;
