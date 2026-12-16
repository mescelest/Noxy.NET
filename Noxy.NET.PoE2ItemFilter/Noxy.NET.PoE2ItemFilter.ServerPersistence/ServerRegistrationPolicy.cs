using Microsoft.EntityFrameworkCore;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.PoE2ItemFilter.ServerPersistence.Tables;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.PoE2ItemFilter.ServerPersistence;

/// <summary>The saved registration mode: Closed until the owner sets it. The server has no roles.</summary>
public class ServerRegistrationPolicy(IDbContextFactory<ServerDataContext> contextFactory, TimeProvider time) : IRegistrationPolicy
{
    public async Task<RegistrationModeEnum> GetMode(IAccountUnitOfWork uow, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        TableServerSetting? setting = await context.ServerSetting.AsNoTracking().FirstOrDefaultAsync(x => x.ID == TableServerSetting.SingleID, cancellationToken);
        return setting?.RegistrationMode ?? RegistrationModeEnum.Closed;
    }

    public Task<Guid?> GetDefaultRoleID(IAccountUnitOfWork uow, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<Guid?>(null);
    }

    public async Task SetMode(RegistrationModeEnum mode, CancellationToken cancellationToken = default)
    {
        await using ServerDataContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        TableServerSetting? setting = await context.ServerSetting.FirstOrDefaultAsync(x => x.ID == TableServerSetting.SingleID, cancellationToken);
        if (setting is null)
        {
            context.ServerSetting.Add(new() { ID = TableServerSetting.SingleID, TimeCreated = time.GetUtcNow().UtcDateTime, RegistrationMode = mode });
        }
        else
        {
            setting.RegistrationMode = mode;
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
