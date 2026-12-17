using Microsoft.EntityFrameworkCore;

namespace Noxy.NET.Shared.Server.Repositories;

public class InviteRepository(DbContext context) : IInviteRepository
{
    private DbSet<TableInvite> Invite => context.Set<TableInvite>();

    public void AddInvite(EntityInvite invite)
    {
        Invite.Add(AccountMapper.Map(invite));
    }

    public async Task<List<EntityInvite>> GetInviteList(CancellationToken cancellationToken = default)
    {
        List<TableInvite> tableList = await Invite.AsNoTracking().OrderByDescending(x => x.TimeCreated).ToListAsync(cancellationToken);
        return [.. tableList.Select(AccountMapper.Map)];
    }

    public async Task<EntityInvite?> FindInvite(Guid id, CancellationToken cancellationToken = default)
    {
        TableInvite? table = await Invite.AsNoTracking().FirstOrDefaultAsync(x => x.ID == id, cancellationToken);
        return table is null ? null : AccountMapper.Map(table);
    }

    public async Task<EntityInvite?> FindInviteByCodeHash(string codeHash, CancellationToken cancellationToken = default)
    {
        TableInvite? table = await Invite.AsNoTracking().FirstOrDefaultAsync(x => x.CodeHash == codeHash, cancellationToken);
        return table is null ? null : AccountMapper.Map(table);
    }

    public async Task<bool> TryConsumeInvite(Guid inviteID, Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        int affected = await Invite
            .Where(x => x.ID == inviteID && x.UsedByUserID == null && x.TimeRevoked == null && x.TimeExpires > now)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.UsedByUserID, userID), cancellationToken);

        return affected == 1;
    }

    public async Task<bool> TryRevokeInvite(Guid id, DateTime now, CancellationToken cancellationToken = default)
    {
        int affected = await Invite
            .Where(x => x.ID == id && x.UsedByUserID == null && x.TimeRevoked == null && x.TimeExpires > now)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.TimeRevoked, now), cancellationToken);

        return affected == 1;
    }

    public async Task RevokeUnusedInvitesOf(Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        await Invite
            .Where(x => x.CreatedByUserID == userID && x.UsedByUserID == null && x.TimeRevoked == null)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.TimeRevoked, now), cancellationToken);
    }

    public async Task<List<EntityUser>> GetUserList(CancellationToken cancellationToken = default)
    {
        List<TableUser> tableList = await context.Set<TableUser>().AsNoTracking().OrderBy(x => x.Email).ToListAsync(cancellationToken);
        return [.. tableList.Select(AccountMapper.Map)];
    }
}
