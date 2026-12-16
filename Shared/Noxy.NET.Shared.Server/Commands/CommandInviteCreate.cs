using Mediator;

namespace Noxy.NET.Shared.Server.Commands;

public record CommandInviteCreate(Guid UserID, string Email, int ExpiryMinutes) : ICommand<ResponseInviteCreated>;
