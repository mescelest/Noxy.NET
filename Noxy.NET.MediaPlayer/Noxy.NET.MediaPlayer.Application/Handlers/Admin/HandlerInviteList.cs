using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerInviteList(IUnitOfWorkFactory factoryUnitOfWork, TimeProvider time) : IQueryHandler<QueryInviteList, List<ResponseInvite>>
{
    public async ValueTask<List<ResponseInvite>> Handle(QueryInviteList query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        DateTime now = time.GetUtcNow().UtcDateTime;
        List<EntityInvite> inviteList = await uow.Admin.GetInviteList(cancellationToken);
        Dictionary<Guid, string> emailMap = (await uow.Admin.GetUserList(cancellationToken)).ToDictionary(x => x.ID, x => x.Email);

        return
        [
            .. inviteList.Select(x => new ResponseInvite
            {
                ID = x.ID,
                Email = x.EmailBound,
                CreatedByUserID = x.CreatedByUserID,
                CreatedByEmail = emailMap.GetValueOrDefault(x.CreatedByUserID),
                TimeCreated = x.TimeCreated,
                TimeExpires = x.TimeExpires,
                Status = x.StatusAt(now),
                UsedByUserID = x.UsedByUserID,
                UsedByEmail = x.UsedByUserID is { } usedBy ? emailMap.GetValueOrDefault(usedBy) : null
            })
        ];
    }
}
