using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// The admin calls of the server, in one place for the UI. The server enforces every right; a refused call throws ApiException (403 with the reason as its title), a network failure HttpRequestException.
public interface IAdminService
{
    Task<ResponseMyRights> GetMyRights();

    // Needs no sign-in: the sign-up screen reads it.
    Task<RegistrationModeEnum> GetRegistrationMode();

    Task<ResponseInviteOptions> GetInviteOptions();

    Task<List<ResponseInvite>> GetInviteList();

    // The answer holds the code, which exists nowhere else.
    Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes);

    Task RevokeInvite(Guid id);

    Task<List<ResponseUser>> GetUserList();

    // A null role takes the role away.
    Task SetUserRole(Guid userID, Guid? roleID);

    Task<List<ResponseRole>> GetRoleList();

    Task<ResponseRole> CreateRole(string name, RightEnum rights);

    Task<ResponseRole> UpdateRole(Guid id, string name, RightEnum rights);

    Task DeleteRole(Guid id);

    // Null when no default role is set.
    Task<Guid?> GetDefaultRole();

    Task SetDefaultRole(Guid? roleID);

    // Super admin only.
    Task SetRegistrationMode(RegistrationModeEnum mode);

    Task SoftRemoveUser(Guid id);

    Task RestoreUser(Guid id);

    Task HardRemoveUser(Guid id);
}
