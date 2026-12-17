using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Shared.Server.Repositories;

public class AuthenticationRepository(DbContext context) : IAuthenticationRepository
{
    public Task<bool> EmailExists(string email, CancellationToken cancellationToken = default)
    {
        return context.Set<TableUser>().AnyAsync(x => x.Email == email, cancellationToken);
    }

    public async Task<EntityUser?> FindUserByID(Guid id, CancellationToken cancellationToken = default)
    {
        TableUser? table = await context.Set<TableUser>().AsNoTracking().FirstOrDefaultAsync(x => x.ID == id, cancellationToken);
        return table is null ? null : AccountMapper.Map(table);
    }

    public async Task<EntityUser?> FindUserByEmail(string email, CancellationToken cancellationToken = default)
    {
        TableUser? table = await context.Set<TableUser>().AsNoTracking().FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
        return table is null ? null : AccountMapper.Map(table);
    }

    public void AddUser(EntityUser user)
    {
        context.Set<TableUser>().Add(AccountMapper.Map(user));
    }

    public async Task<EntityExternalLogin?> FindExternalLogin(ExternalLoginProviderEnum provider, string providerKey, CancellationToken cancellationToken = default)
    {
        TableExternalLogin? table = await context.Set<TableExternalLogin>().AsNoTracking().FirstOrDefaultAsync(x => x.Provider == provider && x.ProviderKey == providerKey, cancellationToken);
        return table is null ? null : AccountMapper.Map(table);
    }

    public void AddExternalLogin(EntityExternalLogin externalLogin)
    {
        context.Set<TableExternalLogin>().Add(AccountMapper.Map(externalLogin));
    }

    public async Task<EntityRefreshToken?> FindRefreshToken(string tokenHash, CancellationToken cancellationToken = default)
    {
        TableRefreshToken? table = await context.Set<TableRefreshToken>().AsNoTracking().FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
        return table is null ? null : AccountMapper.Map(table);
    }

    public void AddRefreshToken(EntityRefreshToken refreshToken)
    {
        context.Set<TableRefreshToken>().Add(AccountMapper.Map(refreshToken));
    }

    public async Task<bool> TryRevokeRefreshToken(Guid id, DateTime time, CancellationToken cancellationToken = default)
    {
        int affected = await context.Set<TableRefreshToken>()
            .Where(x => x.ID == id && x.TimeRevoked == null)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.TimeRevoked, time), cancellationToken);

        return affected == 1;
    }

    public async Task RevokeAllRefreshTokens(Guid userID, DateTime time, CancellationToken cancellationToken = default)
    {
        await context.Set<TableRefreshToken>()
            .Where(x => x.UserID == userID && x.TimeRevoked == null)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.TimeRevoked, time), cancellationToken);
    }

    public Task<int> DeleteExpiredRefreshTokens(DateTime expiredBefore, CancellationToken cancellationToken = default)
    {
        return context.Set<TableRefreshToken>()
            .Where(x => x.TimeExpires < expiredBefore)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
