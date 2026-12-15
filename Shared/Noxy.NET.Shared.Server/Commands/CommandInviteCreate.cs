using Mediator;

namespace Noxy.NET.Server.Commands;

public record CommandInviteCreate(Guid UserID, string Email, int ExpiryMinutes) : ICommand<ResponseInviteCreated>;
