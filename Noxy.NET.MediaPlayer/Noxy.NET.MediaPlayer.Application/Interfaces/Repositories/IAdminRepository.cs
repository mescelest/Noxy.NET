using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;

public interface IAdminRepository
{
    #region -- Server settings --

    // The saved setting, or the defaults (Closed, no default role) when nothing has been saved.
    Task<EntityServerSetting> GetServerSetting(CancellationToken cancellationToken = default);
    Task SetRegistrationMode(RegistrationModeEnum mode, CancellationToken cancellationToken = default);
    Task SetDefaultRole(Guid? roleID, CancellationToken cancellationToken = default);
    Task SetGenreSuggestionsEnabled(bool isEnabled, CancellationToken cancellationToken = default);

    #endregion -- Server settings --

    #region -- Roles --

    Task<List<EntityRole>> GetRoleList(CancellationToken cancellationToken = default);
    Task<EntityRole?> FindRole(Guid id, CancellationToken cancellationToken = default);

    // Roles are unique ignoring case; exceptID leaves out the role being renamed.
    Task<bool> RoleNameExists(string name, Guid? exceptID, CancellationToken cancellationToken = default);
    void AddRole(EntityRole role);

    // False when the role is gone.
    Task<bool> TryUpdateRole(EntityRole role, CancellationToken cancellationToken = default);
    Task DeleteRole(Guid id, CancellationToken cancellationToken = default);
    Task<int> CountUsersWithRole(Guid roleID, CancellationToken cancellationToken = default);

    #endregion -- Roles --

    #region -- Users --

    Task<List<EntityUser>> GetUserList(CancellationToken cancellationToken = default);
    Task SetUserRole(Guid userID, Guid? roleID, CancellationToken cancellationToken = default);
    Task SetUserState(Guid userID, UserStateEnum state, DateTime? timeRemoved, CancellationToken cancellationToken = default);

    // The users soft removed at or before the given time.
    Task<List<Guid>> GetSoftRemovedBefore(DateTime time, CancellationToken cancellationToken = default);

    // The final state of a removed user: banned, with the password, the role and every refresh token gone. The email and login ids stay so the person can never sign up again.
    Task MarkUserHardRemoved(Guid userID, DateTime now, CancellationToken cancellationToken = default);

    #endregion -- Users --

    #region -- Invites --

    void AddInvite(EntityInvite invite);
    Task<List<EntityInvite>> GetInviteList(CancellationToken cancellationToken = default);
    Task<EntityInvite?> FindInvite(Guid id, CancellationToken cancellationToken = default);
    Task<EntityInvite?> FindInviteByCodeHash(string codeHash, CancellationToken cancellationToken = default);

    // Marks the invite used by the user, only while it is waiting (not used, not revoked, not expired at now). True when this call got it: of two at once, one wins.
    Task<bool> TryConsumeInvite(Guid inviteID, Guid userID, DateTime now, CancellationToken cancellationToken = default);

    // Only a waiting invite can be revoked. True when this call revoked it.
    Task<bool> TryRevokeInvite(Guid id, DateTime now, CancellationToken cancellationToken = default);
    Task RevokeUnusedInvitesOf(Guid userID, DateTime now, CancellationToken cancellationToken = default);

    #endregion -- Invites --
}
