using Mediator;

namespace Noxy.NET.Server.Queries;

public record QueryInviteList(Guid UserID) : IQuery<List<ResponseInvite>>;
