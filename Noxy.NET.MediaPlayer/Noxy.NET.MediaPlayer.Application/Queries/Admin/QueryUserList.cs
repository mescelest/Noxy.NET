using Mediator;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Queries.Admin;

public record QueryUserList : IQuery<List<ResponseUser>>;
