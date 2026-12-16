using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AdminServiceTest
{
    private static readonly Guid ID = Guid.CreateVersion7();
    private static readonly Guid OtherID = Guid.CreateVersion7();

    private readonly FakeApiClient _api = new();
    private readonly FakeAuthApiClient _auth = new(TimeProvider.System);
    private readonly AdminService _service;

    public AdminServiceTest()
    {
        _service = new(_api, _auth);
    }

    [Fact]
    public async Task Reads_CallTheApiClientAndReturnItsAnswer()
    {
        Assert.Same(_api.MyRights, await _service.GetMyRights());
        Assert.Same(_api.InviteOptions, await _service.GetInviteOptions());
        Assert.Same(_api.InviteList, await _service.GetInviteList());
        Assert.Same(_api.UserList, await _service.GetUserList());
        Assert.Same(_api.RoleList, await _service.GetRoleList());
        _api.DefaultRoleID = ID;
        Assert.Equal(ID, await _service.GetDefaultRole());

        Assert.Equal(["GetMyRights", "GetInviteOptions", "GetInviteList", "GetUserList", "GetRoleList", "GetDefaultRole"], _api.AdminCallList);
    }

    [Fact]
    public async Task InviteCalls_PassTheirArguments()
    {
        Assert.Same(_api.InviteCreated, await _service.CreateInvite("a@example.com", 60));
        await _service.RevokeInvite(ID);

        Assert.Equal(["CreateInvite:a@example.com:60", $"RevokeInvite:{ID}"], _api.AdminCallList);
    }

    [Fact]
    public async Task UserCalls_PassTheirArguments()
    {
        await _service.SetUserRole(ID, OtherID);
        await _service.SetUserRole(ID, null);
        await _service.SoftRemoveUser(ID);
        await _service.RestoreUser(ID);
        await _service.HardRemoveUser(ID);

        Assert.Equal([$"SetUserRole:{ID}:{OtherID}", $"SetUserRole:{ID}:", $"SoftRemoveUser:{ID}", $"RestoreUser:{ID}", $"HardRemoveUser:{ID}"], _api.AdminCallList);
    }

    [Fact]
    public async Task RoleCalls_PassTheirArguments()
    {
        await _service.CreateRole("Helper", RightEnum.ManageInvites | RightEnum.ManageUsers);
        await _service.UpdateRole(ID, "Boss", RightEnum.ManageRoles);
        await _service.DeleteRole(ID);

        Assert.Equal(["CreateRole:Helper:3", $"UpdateRole:{ID}:Boss:4", $"DeleteRole:{ID}"], _api.AdminCallList);
    }

    [Fact]
    public async Task RegistrationCalls_PassTheirArguments()
    {
        await _service.SetDefaultRole(ID);
        await _service.SetRegistrationMode(RegistrationModeEnum.InviteOnly);

        Assert.Equal([$"SetDefaultRole:{ID}", "SetRegistrationMode:InviteOnly"], _api.AdminCallList);
    }

    [Fact]
    public async Task GetRegistrationMode_AsksTheAnonymousClient()
    {
        _auth.Mode = RegistrationModeEnum.InviteOnly;

        Assert.Equal(RegistrationModeEnum.InviteOnly, await _service.GetRegistrationMode());
        Assert.Empty(_api.AdminCallList);
    }

    [Fact]
    public async Task AFailure_PropagatesToTheCaller()
    {
        _api.AdminFailure = new HttpRequestException("down");

        await Assert.ThrowsAsync<HttpRequestException>(() => _service.GetUserList());
    }
}
