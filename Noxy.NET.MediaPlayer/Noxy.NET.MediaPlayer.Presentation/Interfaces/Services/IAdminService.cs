namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Who the signed-in user is here, and their invites: both are the login server's. A refused call throws ApiException with the reason as its title, a network failure HttpRequestException.
public interface IAdminService
{
    Task<ResponseAccess> GetAccess();

    Task<ResponseInviteOptions> GetInviteOptions();

    Task<List<ResponseInvite>> GetInviteList();

    // The answer holds the code, which the server does not keep: the app keeps it in memory until it closes (see InviteCodeOf).
    Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes);

    // The code of an invite made in this run of the app; null for any other, since the server stores only a hash.
    string? InviteCodeOf(Guid id);

    Task RevokeInvite(Guid id);
}
