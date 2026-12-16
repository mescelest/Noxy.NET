using Mediator;

namespace Noxy.NET.Shared.Server.Handlers;

public class HandlerInviteList(IAccountUnitOfWorkFactory factoryUnitOfWork, TimeProvider time) : IQueryHandler<QueryInviteList, List<ResponseInvite>>
{
    public async ValueTask<List<ResponseInvite>> Handle(QueryInviteList query, CancellationToken cancellationToken)
    {
        await using IAccountUnitOfWork uow = factoryUnitOfWork.Create();

        DateTime now = time.GetUtcNow().UtcDateTime;
        List<EntityInvite> inviteList = await uow.Invites.GetInviteList(cancellationToken);
        Dictionary<Guid, string> emailMap = (await uow.Invites.GetUserList(cancellationToken)).ToDictionary(x => x.ID, x => x.Email);

        return
        [
            .. inviteList.Where(x => x.CreatedByUserID == query.UserID).Select(x => new ResponseInvite
            {
                ID = x.ID,
                Email = x.EmailBound,
                TimeCreated = x.TimeCreated,
                TimeExpires = x.TimeExpires,
                Status = x.StatusAt(now),
                UsedByUserID = x.UsedByUserID,
                UsedByEmail = x.UsedByUserID is { } usedBy ? emailMap.GetValueOrDefault(usedBy) : null
            })
        ];
    }
}
