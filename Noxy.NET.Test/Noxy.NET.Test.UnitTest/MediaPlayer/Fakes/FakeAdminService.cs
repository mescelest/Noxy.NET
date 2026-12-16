using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeAdminService : IAdminService
{
    // What the calls were, in order, for example "RevokeInvite:<id>"; and a failure to throw from every call.
    public List<string> CallList { get; } = [];

    public Exception? Failure { get; set; }

    public ResponseMyRights MyRights { get; set; } = new() { Rights = 0, IsAdministrator = false, Email = "me@example.com" };

    public ResponseInviteOptions InviteOptions { get; set; } = new() { ExpiryMinutesList = [10, 60, 1440, 10080], DefaultMinutes = 1440 };

    public List<ResponseInvite> InviteList { get; set; } = [];

    public ResponseInviteCreated InviteCreated { get; set; } = new() { ID = Guid.CreateVersion7(), Code = "the-code", TimeExpires = DateTime.UtcNow.AddDays(1) };

    public List<ResponseUser> UserList { get; set; } = [];

    public List<ResponseRole> RoleList { get; set; } = [];

    public Guid? DefaultRoleID { get; set; }

    public RegistrationModeEnum Mode { get; set; } = RegistrationModeEnum.Closed;

    // When set, GetMyRights waits for it, so a test can sign out while the call is in flight.
    public Task? MyRightsGate { get; set; }

    private Task Call(string call)
    {
        CallList.Add(call);
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }

    private async Task<T> Call<T>(string call, T result)
    {
        await Call(call);
        return result;
    }

    public Task<ResponseMyRights> GetMyRights()
    {
        return MyRightsGate is null ? Call("GetMyRights", MyRights) : CallAfterGate();
    }

    public Task<RegistrationModeEnum> GetRegistrationMode()
    {
        return Call("GetRegistrationMode", Mode);
    }

    public Task<ResponseInviteOptions> GetInviteOptions()
    {
        return Call("GetInviteOptions", InviteOptions);
    }

    public Task<List<ResponseInvite>> GetInviteList()
    {
        return Call("GetInviteList", InviteList);
    }

    public Task<ResponseInviteCreated> CreateInvite(string email, int expiryMinutes)
    {
        return Call($"CreateInvite:{email}:{expiryMinutes}", InviteCreated);
    }

    public Dictionary<Guid, string> InviteCodeMap { get; } = [];

    public string? InviteCodeOf(Guid id)
    {
        return InviteCodeMap.GetValueOrDefault(id);
    }

    public Task RevokeInvite(Guid id)
    {
        return Call($"RevokeInvite:{id}");
    }

    public Task<List<ResponseUser>> GetUserList()
    {
        return Call("GetUserList", UserList);
    }

    public Task SetUserRole(Guid userID, Guid? roleID)
    {
        return Call($"SetUserRole:{userID}:{roleID}");
    }

    public Task<List<ResponseRole>> GetRoleList()
    {
        return Call("GetRoleList", RoleList);
    }

    public Task<ResponseRole> CreateRole(string name, RightEnum rights)
    {
        return Call($"CreateRole:{name}:{(int)rights}", new ResponseRole { ID = Guid.CreateVersion7(), Name = name, Rights = (int)rights, UserCount = 0 });
    }

    public Task<ResponseRole> UpdateRole(Guid id, string name, RightEnum rights)
    {
        return Call($"UpdateRole:{id}:{name}:{(int)rights}", new ResponseRole { ID = id, Name = name, Rights = (int)rights, UserCount = 0 });
    }

    public Task DeleteRole(Guid id)
    {
        return Call($"DeleteRole:{id}");
    }

    public Task<Guid?> GetDefaultRole()
    {
        return Call("GetDefaultRole", DefaultRoleID);
    }

    public Task SetDefaultRole(Guid? roleID)
    {
        return Call($"SetDefaultRole:{roleID}");
    }

    public Task SetRegistrationMode(RegistrationModeEnum mode)
    {
        Mode = mode;
        return Call($"SetRegistrationMode:{mode}");
    }

    public Task SoftRemoveUser(Guid id)
    {
        return Call($"SoftRemoveUser:{id}");
    }

    public Task RestoreUser(Guid id)
    {
        return Call($"RestoreUser:{id}");
    }

    public Task HardRemoveUser(Guid id)
    {
        return Call($"HardRemoveUser:{id}");
    }

    private async Task<ResponseMyRights> CallAfterGate()
    {
        await MyRightsGate!;
        return await Call("GetMyRights", MyRights);
    }
}
