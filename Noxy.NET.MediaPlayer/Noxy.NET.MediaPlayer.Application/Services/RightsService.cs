using Microsoft.Extensions.Options;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.Shared.Server.Configurations;
using Noxy.NET.Shared.Server.Entities;

namespace Noxy.NET.MediaPlayer.Application.Services;

public class RightsService(IUnitOfWorkFactory factoryUnitOfWork, IOptionsMonitor<ConfigRegistration> configRegistration) : IRightsService
{
    public async Task<UserRights> Get(Guid userID, CancellationToken cancellationToken = default)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityUser? user = await uow.Authentication.FindUserByID(userID, cancellationToken);
        if (user is null || user.State != UserStateEnum.Active) return UserRights.None;

        // Administrator is derived from the config on every check, and only counts for a verified email: removing the email from the config demotes at once, and nobody gets there by registering an address first.
        if (user.IsEmailVerified && configRegistration.CurrentValue.IsAdministratorEmail(user.Email)) return new(RightSet.All, true);

        if (user.RoleID is null) return UserRights.None;

        EntityRole? role = await uow.Admin.FindRole(user.RoleID.Value, cancellationToken);
        return role is null ? UserRights.None : new(role.Rights, false);
    }

    public async Task<bool> IsActive(Guid userID, CancellationToken cancellationToken = default)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        EntityUser? user = await uow.Authentication.FindUserByID(userID, cancellationToken);
        return user is { State: UserStateEnum.Active };
    }
}
