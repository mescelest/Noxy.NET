using Mediator;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.Shared.Server.Entities;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerRightsMine(IUnitOfWorkFactory factoryUnitOfWork, IRightsService serviceRights) : IQueryHandler<QueryRightsMine, ResponseMyRights>
{
    public async ValueTask<ResponseMyRights> Handle(QueryRightsMine query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityUser user = await uow.Authentication.FindUserByID(query.UserID, cancellationToken) ?? throw new UserNotFoundException();
        UserRights rights = await serviceRights.Get(query.UserID, cancellationToken);

        EntityRole? role = user.RoleID is null ? null : await uow.Admin.FindRole(user.RoleID.Value, cancellationToken);

        return new()
        {
            Rights = (int)rights.Rights,
            IsAdministrator = rights.IsAdministrator,
            Email = user.Email,
            RoleName = role?.Name
        };
    }
}
