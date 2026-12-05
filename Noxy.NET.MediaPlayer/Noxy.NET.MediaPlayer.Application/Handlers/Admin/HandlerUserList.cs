using Mediator;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Queries.Admin;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Admin;

public class HandlerUserList(IUnitOfWorkFactory factoryUnitOfWork, IOptionsMonitor<ConfigRegistration> configRegistration) : IQueryHandler<QueryUserList, List<ResponseUser>>
{
    public async ValueTask<List<ResponseUser>> Handle(QueryUserList query, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();
        ConfigRegistration config = configRegistration.CurrentValue;

        List<EntityUser> userList = await uow.Admin.GetUserList(cancellationToken);
        Dictionary<Guid, string> roleNameMap = (await uow.Admin.GetRoleList(cancellationToken)).ToDictionary(x => x.ID, x => x.Name);
        Dictionary<Guid, Guid> inviterMap = (await uow.Admin.GetInviteList(cancellationToken)).ToDictionary(x => x.ID, x => x.CreatedByUserID);
        Dictionary<Guid, string> emailMap = userList.ToDictionary(x => x.ID, x => x.Email);

        return
        [
            .. userList.Select(x =>
            {
                Guid? inviterID = x.InviteID is { } inviteID && inviterMap.TryGetValue(inviteID, out Guid creatorID) ? creatorID : null;

                return new ResponseUser
                {
                    ID = x.ID,
                    Email = x.Email,
                    RoleID = x.RoleID,
                    RoleName = x.RoleID is { } roleID ? roleNameMap.GetValueOrDefault(roleID) : null,
                    State = x.State,
                    TimeRemoved = x.TimeRemoved,
                    TimeSoftRemoveEnds = x.State == UserStateEnum.SoftRemoved ? x.TimeRemoved?.AddDays(config.SoftRemoveGraceDays) : null,
                    InvitedByUserID = inviterID,
                    InvitedByEmail = inviterID is { } inviter ? emailMap.GetValueOrDefault(inviter) : null,
                    IsAdministrator = x.IsEmailVerified && config.IsAdministratorEmail(x.Email)
                };
            })
        ];
    }
}
