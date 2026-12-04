using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Queries.Admin;

public record QueryInviteList(Guid UserID) : IQuery<List<ResponseInvite>>;
