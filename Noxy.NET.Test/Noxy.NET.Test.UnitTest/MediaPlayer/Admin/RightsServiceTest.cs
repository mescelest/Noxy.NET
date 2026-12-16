using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.Shared.Server.Configurations;
using Noxy.NET.Shared.Server.Entities;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class RightsServiceTest
{
    private const string OwnerEmail = "owner@example.com";
    private const RightEnum EveryRight = RightEnum.ManageInvites | RightEnum.ManageUsers | RightEnum.ManageRoles | RightEnum.RemoveUsers;

    private readonly FakeStore _store = new();
    private readonly FakeOptionsMonitor<ConfigRegistration> _config = new(new() { AdministratorEmailList = [OwnerEmail] });
    private readonly RightsService _service;

    public RightsServiceTest()
    {
        _service = new(new FakeUnitOfWorkFactory(_store), _config);
    }

    private EntityUser AddUser(string email = "user@example.com", bool verified = false, EntityRole? role = null, UserStateEnum state = UserStateEnum.Active)
    {
        EntityUser user = new() { Email = email, IsEmailVerified = verified, RoleID = role?.ID, State = state };
        _store.UserList.Add(user);
        return user;
    }

    private EntityRole AddRole(RightEnum rights)
    {
        EntityRole role = new() { Name = "Role " + _store.RoleList.Count, Rights = rights };
        _store.RoleList.Add(role);
        return role;
    }

    [Fact]
    public async Task NoRole_HasNoRights()
    {
        EntityUser user = AddUser();

        UserRights rights = await _service.Get(user.ID, TestContext.Current.CancellationToken);

        Assert.Equal(RightEnum.None, rights.Rights);
        Assert.False(rights.IsAdministrator);
    }

    [Fact]
    public async Task Role_GivesItsRights()
    {
        EntityUser user = AddUser(role: AddRole(RightEnum.ManageInvites | RightEnum.ManageUsers));

        UserRights rights = await _service.Get(user.ID, TestContext.Current.CancellationToken);

        Assert.Equal(RightEnum.ManageInvites | RightEnum.ManageUsers, rights.Rights);
        Assert.True(rights.Has(RightEnum.ManageUsers));
        Assert.False(rights.Has(RightEnum.RemoveUsers));
    }

    [Fact]
    public async Task AdministratorEmail_VerifiedAndActive_HasEveryRight_IgnoringRole()
    {
        EntityUser user = AddUser(OwnerEmail, true, AddRole(RightEnum.ManageInvites));

        UserRights rights = await _service.Get(user.ID, TestContext.Current.CancellationToken);

        Assert.True(rights.IsAdministrator);
        Assert.Equal(EveryRight, rights.Rights);
    }

    [Fact]
    public async Task AdministratorEmail_Unverified_HasNoAdministratorPower_AndFallsBackToItsRole()
    {
        EntityUser user = AddUser(OwnerEmail, false, AddRole(RightEnum.ManageInvites));

        UserRights rights = await _service.Get(user.ID, TestContext.Current.CancellationToken);

        Assert.False(rights.IsAdministrator);
        Assert.Equal(RightEnum.ManageInvites, rights.Rights);
    }

    [Fact]
    public async Task EmailRemovedFromConfig_LosesPowerAtOnce()
    {
        EntityUser user = AddUser(OwnerEmail, true);
        Assert.True((await _service.Get(user.ID, TestContext.Current.CancellationToken)).IsAdministrator);

        _config.CurrentValue = new() { AdministratorEmailList = [] };

        UserRights rights = await _service.Get(user.ID, TestContext.Current.CancellationToken);
        Assert.False(rights.IsAdministrator);
        Assert.Equal(RightEnum.None, rights.Rights);
    }

    [Theory]
    [InlineData(UserStateEnum.SoftRemoved)]
    [InlineData(UserStateEnum.HardRemoved)]
    public async Task RemovedUser_HasNothing_EvenAsAdministrator(UserStateEnum state)
    {
        EntityUser user = AddUser(OwnerEmail, true, AddRole(EveryRight), state);

        UserRights rights = await _service.Get(user.ID, TestContext.Current.CancellationToken);

        Assert.Equal(UserRights.None, rights);
    }

    [Fact]
    public async Task UnknownUser_HasNothing()
    {
        Assert.Equal(UserRights.None, await _service.Get(Guid.CreateVersion7(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task IsActive_TrueOnlyForAnActiveUser()
    {
        EntityUser active = AddUser("a@example.com");
        EntityUser soft = AddUser("b@example.com", state: UserStateEnum.SoftRemoved);
        EntityUser hard = AddUser("c@example.com", state: UserStateEnum.HardRemoved);

        Assert.True(await _service.IsActive(active.ID, TestContext.Current.CancellationToken));
        Assert.False(await _service.IsActive(soft.ID, TestContext.Current.CancellationToken));
        Assert.False(await _service.IsActive(hard.ID, TestContext.Current.CancellationToken));
        Assert.False(await _service.IsActive(Guid.CreateVersion7(), TestContext.Current.CancellationToken));
    }
}
