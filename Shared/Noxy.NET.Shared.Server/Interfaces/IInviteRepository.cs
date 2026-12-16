namespace Noxy.NET.Shared.Server.Interfaces;

public interface IInviteRepository
{
    void AddInvite(EntityInvite invite);

    // Newest first.
    Task<List<EntityInvite>> GetInviteList(CancellationToken cancellationToken = default);
    Task<EntityInvite?> FindInvite(Guid id, CancellationToken cancellationToken = default);
    Task<EntityInvite?> FindInviteByCodeHash(string codeHash, CancellationToken cancellationToken = default);

    // Marks a waiting invite as used by the user. False when it is no longer waiting: used, revoked or expired.
    Task<bool> TryConsumeInvite(Guid inviteID, Guid userID, DateTime now, CancellationToken cancellationToken = default);

    // Revokes a waiting invite. False when it is not waiting.
    Task<bool> TryRevokeInvite(Guid id, DateTime now, CancellationToken cancellationToken = default);
    Task RevokeUnusedInvitesOf(Guid userID, DateTime now, CancellationToken cancellationToken = default);

    // Every account by email, to name who made and who used an invite.
    Task<List<EntityUser>> GetUserList(CancellationToken cancellationToken = default);
}
