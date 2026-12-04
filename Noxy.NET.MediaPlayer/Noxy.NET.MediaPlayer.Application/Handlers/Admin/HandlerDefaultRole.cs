using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerDefaultRole(IUnitOfWorkFactory factoryUnitOfWork) : IQueryHandler<QueryDefaultRole, ResponseDefaultRole>
{
    public async ValueTask<ResponseDefaultRole> Handle(QueryDefaultRole query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        return new() { RoleID = (await uow.Admin.GetServerSetting(cancellationToken)).DefaultRoleID };
    }
}
