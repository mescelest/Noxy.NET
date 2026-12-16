using Mediator;

namespace Noxy.NET.Shared.Server.Commands;

public record CommandInviteRevoke(Guid ID) : ICommand;
