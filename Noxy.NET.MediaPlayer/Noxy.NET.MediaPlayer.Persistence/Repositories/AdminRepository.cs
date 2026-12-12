using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Persistence.Interfaces.Mappers;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;

namespace Noxy.NET.MediaPlayer.Persistence.Repositories;

public class AdminRepository(DataContext context, IEntityToTableMapper mapperE2T, ITableToEntityMapper mapperT2E) : IAdminRepository
{
    #region -- Server settings --

    public async Task<EntityServerSetting> GetServerSetting(CancellationToken cancellationToken = default)
    {
        TableServerSetting? table = await context.ServerSetting.AsNoTracking().FirstOrDefaultAsync(x => x.ID == TableServerSetting.SingleID, cancellationToken);
        return table is null ? new() : mapperT2E.Map(table);
    }

    public async Task SetRegistrationMode(RegistrationModeEnum mode, CancellationToken cancellationToken = default)
    {
        await EnsureServerSetting(cancellationToken);
        await context.ServerSetting
            .Where(x => x.ID == TableServerSetting.SingleID)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.RegistrationMode, mode), cancellationToken);
    }

    public async Task SetDefaultRole(Guid? roleID, CancellationToken cancellationToken = default)
    {
        await EnsureServerSetting(cancellationToken);
        await context.ServerSetting
            .Where(x => x.ID == TableServerSetting.SingleID)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.DefaultRoleID, roleID), cancellationToken);
    }

    public async Task SetGenreSuggestionsEnabled(bool isEnabled, CancellationToken cancellationToken = default)
    {
        await EnsureServerSetting(cancellationToken);
        await context.ServerSetting
            .Where(x => x.ID == TableServerSetting.SingleID)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.GenreSuggestionsEnabled, isEnabled), cancellationToken);
    }

    // The row is made on first use, so reading before anything was saved needs no row.
    private async Task EnsureServerSetting(CancellationToken cancellationToken)
    {
        if (await context.ServerSetting.AnyAsync(x => x.ID == TableServerSetting.SingleID, cancellationToken)) return;

        context.ServerSetting.Add(new() { ID = TableServerSetting.SingleID, TimeCreated = DateTime.UtcNow, RegistrationMode = RegistrationModeEnum.Closed });
        await context.SaveChangesAsync(cancellationToken);
    }

    #endregion -- Server settings --

    #region -- Roles --

    public async Task<List<EntityRole>> GetRoleList(CancellationToken cancellationToken = default)
    {
        List<TableRole> tableList = await context.Role.AsNoTracking().OrderBy(x => x.NameKey).ToListAsync(cancellationToken);
        return [.. tableList.Select(mapperT2E.Map)];
    }

    public async Task<EntityRole?> FindRole(Guid id, CancellationToken cancellationToken = default)
    {
        TableRole? table = await context.Role.AsNoTracking().FirstOrDefaultAsync(x => x.ID == id, cancellationToken);
        return table is null ? null : mapperT2E.Map(table);
    }

    public Task<bool> RoleNameExists(string name, Guid? exceptID, CancellationToken cancellationToken = default)
    {
        string key = name.Trim().ToLowerInvariant();
        return context.Role.AnyAsync(x => x.NameKey == key && x.ID != exceptID, cancellationToken);
    }

    public void AddRole(EntityRole role)
    {
        context.Role.Add(mapperE2T.Map(role));
    }

    public async Task<bool> TryUpdateRole(EntityRole role, CancellationToken cancellationToken = default)
    {
        TableRole table = mapperE2T.Map(role);
        int affected = await context.Role
            .Where(x => x.ID == role.ID)
            .ExecuteUpdateAsync(x => x
                .SetProperty(e => e.Name, table.Name)
                .SetProperty(e => e.NameKey, table.NameKey)
                .SetProperty(e => e.Rights, table.Rights), cancellationToken);

        return affected == 1;
    }

    public async Task DeleteRole(Guid id, CancellationToken cancellationToken = default)
    {
        await context.Role.Where(x => x.ID == id).ExecuteDeleteAsync(cancellationToken);
    }

    public Task<int> CountUsersWithRole(Guid roleID, CancellationToken cancellationToken = default)
    {
        return context.User.CountAsync(x => x.RoleID == roleID, cancellationToken);
    }

    #endregion -- Roles --

    #region -- Users --

    public async Task<List<EntityUser>> GetUserList(CancellationToken cancellationToken = default)
    {
        List<TableUser> tableList = await context.User.AsNoTracking().OrderBy(x => x.Email).ToListAsync(cancellationToken);
        return [.. tableList.Select(mapperT2E.Map)];
    }

    public async Task SetUserRole(Guid userID, Guid? roleID, CancellationToken cancellationToken = default)
    {
        await context.User
            .Where(x => x.ID == userID)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.RoleID, roleID), cancellationToken);
    }

    public async Task SetUserState(Guid userID, UserStateEnum state, DateTime? timeRemoved, CancellationToken cancellationToken = default)
    {
        await context.User
            .Where(x => x.ID == userID)
            .ExecuteUpdateAsync(x => x
                .SetProperty(e => e.State, state)
                .SetProperty(e => e.TimeRemoved, timeRemoved), cancellationToken);
    }

    public Task<List<Guid>> GetSoftRemovedBefore(DateTime time, CancellationToken cancellationToken = default)
    {
        return context.User
            .Where(x => x.State == UserStateEnum.SoftRemoved && x.TimeRemoved <= time)
            .Select(x => x.ID)
            .ToListAsync(cancellationToken);
    }

    public async Task MarkUserHardRemoved(Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        await context.RefreshToken.Where(x => x.UserID == userID).ExecuteDeleteAsync(cancellationToken);
        await context.User
            .Where(x => x.ID == userID)
            .ExecuteUpdateAsync(x => x
                .SetProperty(e => e.State, UserStateEnum.HardRemoved)
                .SetProperty(e => e.TimeRemoved, e => e.TimeRemoved ?? now)
                .SetProperty(e => e.PasswordHash, (string?)null)
                .SetProperty(e => e.RoleID, (Guid?)null), cancellationToken);
    }

    #endregion -- Users --

    #region -- Invites --

    public void AddInvite(EntityInvite invite)
    {
        context.Invite.Add(mapperE2T.Map(invite));
    }

    public async Task<List<EntityInvite>> GetInviteList(CancellationToken cancellationToken = default)
    {
        List<TableInvite> tableList = await context.Invite.AsNoTracking().OrderByDescending(x => x.TimeCreated).ToListAsync(cancellationToken);
        return [.. tableList.Select(mapperT2E.Map)];
    }

    public async Task<EntityInvite?> FindInvite(Guid id, CancellationToken cancellationToken = default)
    {
        TableInvite? table = await context.Invite.AsNoTracking().FirstOrDefaultAsync(x => x.ID == id, cancellationToken);
        return table is null ? null : mapperT2E.Map(table);
    }

    public async Task<EntityInvite?> FindInviteByCodeHash(string codeHash, CancellationToken cancellationToken = default)
    {
        TableInvite? table = await context.Invite.AsNoTracking().FirstOrDefaultAsync(x => x.CodeHash == codeHash, cancellationToken);
        return table is null ? null : mapperT2E.Map(table);
    }

    public async Task<bool> TryConsumeInvite(Guid inviteID, Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        int affected = await context.Invite
            .Where(x => x.ID == inviteID && x.UsedByUserID == null && x.TimeRevoked == null && x.TimeExpires > now)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.UsedByUserID, userID), cancellationToken);

        return affected == 1;
    }

    public async Task<bool> TryRevokeInvite(Guid id, DateTime now, CancellationToken cancellationToken = default)
    {
        int affected = await context.Invite
            .Where(x => x.ID == id && x.UsedByUserID == null && x.TimeRevoked == null && x.TimeExpires > now)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.TimeRevoked, now), cancellationToken);

        return affected == 1;
    }

    public async Task RevokeUnusedInvitesOf(Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        await context.Invite
            .Where(x => x.CreatedByUserID == userID && x.UsedByUserID == null && x.TimeRevoked == null)
            .ExecuteUpdateAsync(x => x.SetProperty(e => e.TimeRevoked, now), cancellationToken);
    }

    #endregion -- Invites --
}
