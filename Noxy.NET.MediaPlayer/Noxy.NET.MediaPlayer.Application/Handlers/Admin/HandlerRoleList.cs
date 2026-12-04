using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerRoleList(IUnitOfWorkFactory factoryUnitOfWork) : IQueryHandler<QueryRoleList, List<ResponseRole>>
{
    public async ValueTask<List<ResponseRole>> Handle(QueryRoleList query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        List<EntityRole> roleList = await uow.Admin.GetRoleList(cancellationToken);
        Dictionary<Guid, int> countMap = (await uow.Admin.GetUserList(cancellationToken)).Where(x => x.RoleID is not null).GroupBy(x => x.RoleID!.Value).ToDictionary(x => x.Key, x => x.Count());

        return [.. roleList.Select(x => new ResponseRole { ID = x.ID, Name = x.Name, Rights = (int)x.Rights, UserCount = countMap.GetValueOrDefault(x.ID) })];
    }
}
