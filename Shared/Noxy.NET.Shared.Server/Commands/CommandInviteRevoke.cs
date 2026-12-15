using Mediator;

namespace Noxy.NET.Server.Commands;

public record CommandInviteRevoke(Guid ID) : ICommand;
