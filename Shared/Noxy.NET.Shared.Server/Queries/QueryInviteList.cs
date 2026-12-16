using Mediator;

namespace Noxy.NET.Shared.Server.Queries;

public record QueryInviteList(Guid UserID) : IQuery<List<ResponseInvite>>;
