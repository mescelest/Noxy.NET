using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.MediaPlayer.Application.Services;

/// <summary>The saved server settings and roles, as the account library asks for them.</summary>
public class RegistrationPolicy : IRegistrationPolicy
{
    public async Task<RegistrationModeEnum> GetMode(IAccountUnitOfWork uow, CancellationToken cancellationToken = default)
    {
        return (await Own(uow).Admin.GetServerSetting(cancellationToken)).RegistrationMode;
    }

    public async Task<Guid?> GetDefaultRoleID(IAccountUnitOfWork uow, CancellationToken cancellationToken = default)
    {
        IUnitOfWork own = Own(uow);
        EntityServerSetting setting = await own.Admin.GetServerSetting(cancellationToken);
        if (setting.DefaultRoleID is null) return null;

        EntityRole? role = await own.Admin.FindRole(setting.DefaultRoleID.Value, cancellationToken);
        return role?.ID;
    }

    private static IUnitOfWork Own(IAccountUnitOfWork uow)
    {
        return uow as IUnitOfWork ?? throw new InvalidOperationException("The media player's registration policy needs the media player's unit of work.");
    }
}
