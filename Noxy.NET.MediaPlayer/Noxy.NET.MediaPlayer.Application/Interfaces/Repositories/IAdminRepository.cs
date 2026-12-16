using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.Shared.Server.Interfaces;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;

public interface IAdminRepository : IInviteRepository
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

    Task SetUserRole(Guid userID, Guid? roleID, CancellationToken cancellationToken = default);
    Task SetUserState(Guid userID, UserStateEnum state, DateTime? timeRemoved, CancellationToken cancellationToken = default);

    // The users soft removed at or before the given time.
    Task<List<Guid>> GetSoftRemovedBefore(DateTime time, CancellationToken cancellationToken = default);

    // The final state of a removed user: banned, with the password, the role and every refresh token gone. The email and login ids stay so the person can never sign up again.
    Task MarkUserHardRemoved(Guid userID, DateTime now, CancellationToken cancellationToken = default);

    #endregion -- Users --
}
