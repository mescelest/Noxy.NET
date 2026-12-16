using System.Collections.Concurrent;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class AdminService(IApiClient clientApi, IAuthApiClient clientAuthApi) : IAdminService
{
    // The codes of the invites made since the app started. Only in memory: the server keeps a hash, and nothing is written to disk.
    private readonly ConcurrentDictionary<Guid, string> _inviteCodeMap = new();

    public async Task<ResponseMyRights> GetMyRights()
    {
        return await clientApi.GetMyRights();
    }

    public async Task<RegistrationModeEnum> GetRegistrationMode()
    {
        return await clientAuthApi.GetRegistrationMode();
    }

    public async Task<ResponseInviteOptions> GetInviteOptions()
    {
        return await clientApi.GetInviteOptions();
    }

    public async Task<List<ResponseInvite>> GetInviteList()
    {
        return await clientApi.GetInviteList();
    }

    public async Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes)
    {
        ResponseInviteCreated created = await clientApi.CreateInvite(email, expiryMinutes);
        _inviteCodeMap[created.ID] = created.Code;

        return created;
    }

    public string? InviteCodeOf(Guid id)
    {
        return _inviteCodeMap.GetValueOrDefault(id);
    }

    public async Task RevokeInvite(Guid id)
    {
        await clientApi.RevokeInvite(id);
    }

    public async Task<List<ResponseUser>> GetUserList()
    {
        return await clientApi.GetUserList();
    }

    public async Task SetUserRole(Guid userID, Guid? roleID)
    {
        await clientApi.SetUserRole(userID, roleID);
    }

    public async Task<List<ResponseRole>> GetRoleList()
    {
        return await clientApi.GetRoleList();
    }

    public async Task<ResponseRole> CreateRole(string name, RightEnum rights)
    {
        return await clientApi.CreateRole(name, rights);
    }

    public async Task<ResponseRole> UpdateRole(Guid id, string name, RightEnum rights)
    {
        return await clientApi.UpdateRole(id, name, rights);
    }

    public async Task DeleteRole(Guid id)
    {
        await clientApi.DeleteRole(id);
    }

    public async Task<Guid?> GetDefaultRole()
    {
        return await clientApi.GetDefaultRole();
    }

    public async Task SetDefaultRole(Guid? roleID)
    {
        await clientApi.SetDefaultRole(roleID);
    }

    public async Task SetRegistrationMode(RegistrationModeEnum mode)
    {
        await clientApi.SetRegistrationMode(mode);
    }

    public async Task SoftRemoveUser(Guid id)
    {
        await clientApi.SoftRemoveUser(id);
    }

    public async Task RestoreUser(Guid id)
    {
        await clientApi.RestoreUser(id);
    }

    public async Task HardRemoveUser(Guid id)
    {
        await clientApi.HardRemoveUser(id);
    }
}
