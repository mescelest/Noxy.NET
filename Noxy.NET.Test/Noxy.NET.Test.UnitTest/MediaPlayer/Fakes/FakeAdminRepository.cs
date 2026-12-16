using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.Shared.Server.Entities;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeAdminRepository(FakeStore store) : IAdminRepository
{
    private readonly List<EntityRole> _pendingRoles = [];
    private readonly List<EntityInvite> _pendingInvites = [];

    public void Flush()
    {
        store.RoleList.AddRange(_pendingRoles);
        store.InviteList.AddRange(_pendingInvites);

        _pendingRoles.Clear();
        _pendingInvites.Clear();
    }

    #region -- Server settings --

    public Task<EntityServerSetting> GetServerSetting(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new EntityServerSetting { RegistrationMode = store.ServerSetting.RegistrationMode, DefaultRoleID = store.ServerSetting.DefaultRoleID });
    }

    public Task SetRegistrationMode(RegistrationModeEnum mode, CancellationToken cancellationToken = default)
    {
        store.ServerSetting.RegistrationMode = mode;
        return Task.CompletedTask;
    }

    public Task SetDefaultRole(Guid? roleID, CancellationToken cancellationToken = default)
    {
        store.ServerSetting.DefaultRoleID = roleID;
        return Task.CompletedTask;
    }

    public Task SetGenreSuggestionsEnabled(bool isEnabled, CancellationToken cancellationToken = default)
    {
        store.ServerSetting.GenreSuggestionsEnabled = isEnabled;
        return Task.CompletedTask;
    }

    #endregion -- Server settings --

    #region -- Roles --

    public Task<List<EntityRole>> GetRoleList(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.RoleList.OrderBy(x => x.Name.ToLowerInvariant(), StringComparer.Ordinal).ToList());
    }

    public Task<EntityRole?> FindRole(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.RoleList.FirstOrDefault(x => x.ID == id));
    }

    public Task<bool> RoleNameExists(string name, Guid? exceptID, CancellationToken cancellationToken = default)
    {
        string key = name.Trim().ToLowerInvariant();
        return Task.FromResult(store.RoleList.Any(x => x.ID != exceptID && x.Name.Trim().ToLowerInvariant() == key));
    }

    public void AddRole(EntityRole role)
    {
        _pendingRoles.Add(role);
    }

    public Task<bool> TryUpdateRole(EntityRole role, CancellationToken cancellationToken = default)
    {
        EntityRole? existing = store.RoleList.FirstOrDefault(x => x.ID == role.ID);
        if (existing is null) return Task.FromResult(false);

        existing.Name = role.Name;
        existing.Rights = role.Rights;
        return Task.FromResult(true);
    }

    public Task DeleteRole(Guid id, CancellationToken cancellationToken = default)
    {
        store.RoleList.RemoveAll(x => x.ID == id);
        return Task.CompletedTask;
    }

    public Task<int> CountUsersWithRole(Guid roleID, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.UserList.Count(x => x.RoleID == roleID));
    }

    #endregion -- Roles --

    #region -- Users --

    public Task<List<EntityUser>> GetUserList(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.UserList.OrderBy(x => x.Email, StringComparer.Ordinal).ToList());
    }

    public Task SetUserRole(Guid userID, Guid? roleID, CancellationToken cancellationToken = default)
    {
        EntityUser? user = store.UserList.FirstOrDefault(x => x.ID == userID);
        user?.RoleID = roleID;
        return Task.CompletedTask;
    }

    public Task SetUserState(Guid userID, UserStateEnum state, DateTime? timeRemoved, CancellationToken cancellationToken = default)
    {
        EntityUser? user = store.UserList.FirstOrDefault(x => x.ID == userID);
        if (user is not null)
        {
            user.State = state;
            user.TimeRemoved = timeRemoved;
        }

        return Task.CompletedTask;
    }

    public Task<List<Guid>> GetSoftRemovedBefore(DateTime time, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.UserList.Where(x => x.State == UserStateEnum.SoftRemoved && x.TimeRemoved <= time).Select(x => x.ID).ToList());
    }

    public Task MarkUserHardRemoved(Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        store.RefreshTokenList.RemoveAll(x => x.UserID == userID);
        EntityUser? user = store.UserList.FirstOrDefault(x => x.ID == userID);
        if (user is not null)
        {
            user.State = UserStateEnum.HardRemoved;
            user.TimeRemoved ??= now;
            user.PasswordHash = null;
            user.RoleID = null;
        }

        return Task.CompletedTask;
    }

    #endregion -- Users --

    #region -- Invites --

    public void AddInvite(EntityInvite invite)
    {
        _pendingInvites.Add(invite);
    }

    public Task<List<EntityInvite>> GetInviteList(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.InviteList.OrderByDescending(x => x.TimeCreated).ToList());
    }

    public Task<EntityInvite?> FindInvite(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.InviteList.FirstOrDefault(x => x.ID == id));
    }

    public Task<EntityInvite?> FindInviteByCodeHash(string codeHash, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.InviteList.FirstOrDefault(x => x.CodeHash == codeHash));
    }

    public Task<bool> TryConsumeInvite(Guid inviteID, Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        EntityInvite? invite = store.InviteList.FirstOrDefault(x => x.ID == inviteID);
        if (invite is null || store.LoseInviteRace || invite.StatusAt(now) != InviteStatusEnum.Waiting) return Task.FromResult(false);

        invite.UsedByUserID = userID;
        return Task.FromResult(true);
    }

    public Task<bool> TryRevokeInvite(Guid id, DateTime now, CancellationToken cancellationToken = default)
    {
        EntityInvite? invite = store.InviteList.FirstOrDefault(x => x.ID == id);
        if (invite is null || invite.StatusAt(now) != InviteStatusEnum.Waiting) return Task.FromResult(false);

        invite.TimeRevoked = now;
        return Task.FromResult(true);
    }

    public Task RevokeUnusedInvitesOf(Guid userID, DateTime now, CancellationToken cancellationToken = default)
    {
        foreach (EntityInvite invite in store.InviteList.Where(x => x.CreatedByUserID == userID && x.UsedByUserID is null && x.TimeRevoked is null))
        {
            invite.TimeRevoked = now;
        }

        return Task.CompletedTask;
    }

    #endregion -- Invites --
}
