using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Handlers.Admin;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.Shared.Server.Configurations;
using Noxy.NET.Shared.Server.Entities;
using Noxy.NET.Shared.Server.Handlers;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class RoleAndUserHandlerTest
{
    private const RightEnum Invites = RightEnum.ManageInvites;
    private const RightEnum Users = RightEnum.ManageUsers;
    private const RightEnum Roles = RightEnum.ManageRoles;

    private readonly FakeStore _store = new();
    private readonly FakeRightsService _rights = new();
    private readonly FakeUnitOfWorkFactory _factory;
    private readonly EntityUser _caller = new() { Email = "caller@example.com" };

    public RoleAndUserHandlerTest()
    {
        _factory = new(_store);
        _store.UserList.Add(_caller);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void CallerHolds(RightEnum rights, bool administrator = false)
    {
        _rights.RightsMap[_caller.ID] = new(rights, administrator);
    }

    private EntityRole AddRole(string name, RightEnum rights = RightEnum.None)
    {
        EntityRole role = new() { Name = name, Rights = rights };
        _store.RoleList.Add(role);
        return role;
    }

    private EntityUser AddUser(string email, EntityRole? role = null)
    {
        EntityUser user = new() { Email = email, RoleID = role?.ID };
        _store.UserList.Add(user);
        return user;
    }

    private Task<ResponseRole> Create(string name, RightEnum rights) => new HandlerRoleCreate(_factory, _rights).Handle(new(_caller.ID, name, (int)rights), Token).AsTask();
    private Task<ResponseRole> Update(Guid id, string name, RightEnum rights) => new HandlerRoleUpdate(_factory, _rights).Handle(new(_caller.ID, id, name, (int)rights), Token).AsTask();
    private Task Delete(Guid id) => new HandlerRoleDelete(_factory).Handle(new(_caller.ID, id), Token).AsTask();
    private Task SetUserRole(Guid targetID, Guid? roleID) => new HandlerUserRoleSet(_factory, _rights).Handle(new(_caller.ID, targetID, roleID), Token).AsTask();
    private Task SetDefaultRole(Guid? roleID) => new HandlerDefaultRoleSet(_factory, _rights).Handle(new(_caller.ID, roleID), Token).AsTask();

    #region -- Roles --

    [Fact]
    public async Task CreateRole_StoresTheTrimmedNameAndTheRights()
    {
        CallerHolds(Roles | Invites);

        ResponseRole response = await Create("  Helper ", Invites);

        EntityRole stored = Assert.Single(_store.RoleList);
        Assert.Equal("Helper", stored.Name);
        Assert.Equal(Invites, stored.Rights);
        Assert.Equal(stored.ID, response.ID);
    }

    [Fact]
    public async Task CreateRole_CannotContainRightsTheCreatorLacks()
    {
        CallerHolds(Roles | Invites);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Create("Boss", Invites | RightEnum.RemoveUsers));

        Assert.Empty(_store.RoleList);
    }

    [Fact]
    public async Task CreateRole_AnAdministratorCanHoldAnyRight()
    {
        CallerHolds(RightSet.All, true);

        await Create("Boss", RightSet.All);

        Assert.Equal(RightSet.All, Assert.Single(_store.RoleList).Rights);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateRole_RefusesABlankName(string name)
    {
        CallerHolds(Roles);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Create(name, RightEnum.None));
    }

    [Fact]
    public async Task CreateRole_RefusesATooLongName_AndRightsThatDoNotExist()
    {
        CallerHolds(RightSet.All, true);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Create(new('x', 51), RightEnum.None));
        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => new HandlerRoleCreate(_factory, _rights).Handle(new(_caller.ID, "Odd", 1 << 20), Token).AsTask());
    }

    [Fact]
    public async Task CreateRole_RefusesATakenNameIgnoringCase()
    {
        CallerHolds(Roles);
        AddRole("Family");

        await Assert.ThrowsAsync<RoleNameInUseException>(() => Create("FAMILY", RightEnum.None));
    }

    [Fact]
    public async Task UpdateRole_ChangesNameAndRights_WithinTheEditorsOwn()
    {
        CallerHolds(Roles | Invites | Users);
        EntityRole role = AddRole("Helper", Invites);

        ResponseRole response = await Update(role.ID, "Senior helper", Invites | Users);

        Assert.Equal("Senior helper", role.Name);
        Assert.Equal(Invites | Users, role.Rights);
        Assert.Equal((int)(Invites | Users), response.Rights);
    }

    [Fact]
    public async Task UpdateRole_CannotAddRightsTheEditorLacks()
    {
        CallerHolds(Roles | Invites);
        EntityRole role = AddRole("Helper", Invites);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Update(role.ID, "Helper", Invites | RightEnum.RemoveUsers));

        Assert.Equal(Invites, role.Rights);
    }

    [Fact]
    public async Task UpdateRole_CannotEditARoleThatHoldsRightsTheEditorLacks()
    {
        CallerHolds(Roles | Invites);
        EntityRole role = AddRole("Remover", RightEnum.RemoveUsers);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Update(role.ID, "Remover", RightEnum.None));

        Assert.Equal(RightEnum.RemoveUsers, role.Rights);
    }

    [Fact]
    public async Task UpdateRole_CannotEditTheRoleTheEditorHolds()
    {
        EntityRole own = AddRole("Mine", Roles | Invites);
        _caller.RoleID = own.ID;
        CallerHolds(Roles | Invites);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Update(own.ID, "Mine", Roles | Invites));
    }

    [Fact]
    public async Task UpdateRole_UnknownRole_Throws_AndATakenNameIsRefused_ButItsOwnNameIsFine()
    {
        CallerHolds(Roles);
        EntityRole one = AddRole("One");
        AddRole("Two");

        await Assert.ThrowsAsync<RoleNotFoundException>(() => Update(Guid.CreateVersion7(), "X", RightEnum.None));
        await Assert.ThrowsAsync<RoleNameInUseException>(() => Update(one.ID, "two", RightEnum.None));
        await Update(one.ID, "ONE", RightEnum.None);
    }

    [Fact]
    public async Task DeleteRole_RemovesAnUnusedRole()
    {
        CallerHolds(Roles);
        EntityRole role = AddRole("Spare");

        await Delete(role.ID);

        Assert.Empty(_store.RoleList);
    }

    [Fact]
    public async Task DeleteRole_RefusedWhileUsersHaveIt()
    {
        CallerHolds(Roles);
        EntityRole role = AddRole("Family");
        AddUser("a@example.com", role);

        await Assert.ThrowsAsync<RoleInUseException>(() => Delete(role.ID));

        Assert.Single(_store.RoleList);
    }

    [Fact]
    public async Task DeleteRole_RefusedWhileItIsTheDefault()
    {
        CallerHolds(Roles);
        EntityRole role = AddRole("Family");
        _store.ServerSetting.DefaultRoleID = role.ID;

        await Assert.ThrowsAsync<RoleInUseException>(() => Delete(role.ID));
    }

    [Fact]
    public async Task DeleteRole_CannotDeleteTheRoleTheEditorHolds_AndUnknownThrows()
    {
        EntityRole own = AddRole("Mine", Roles);
        _caller.RoleID = own.ID;
        CallerHolds(Roles);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Delete(own.ID));
        await Assert.ThrowsAsync<RoleNotFoundException>(() => Delete(Guid.CreateVersion7()));
    }

    [Fact]
    public async Task RoleList_CountsTheUsersOfEachRole()
    {
        EntityRole family = AddRole("Family");
        AddRole("Empty");
        AddUser("a@example.com", family);
        AddUser("b@example.com", family);

        List<ResponseRole> list = await new HandlerRoleList(_factory).Handle(new(), Token).AsTask();

        Assert.Equal(2, list.Single(x => x.Name == "Family").UserCount);
        Assert.Equal(0, list.Single(x => x.Name == "Empty").UserCount);
    }

    #endregion -- Roles --

    #region -- Users and the default role --

    [Fact]
    public async Task SetUserRole_AssignsARoleWithinTheCallersRights_OrNone()
    {
        CallerHolds(Users | Invites);
        EntityRole role = AddRole("Helper", Invites);
        EntityUser target = AddUser("a@example.com");

        await SetUserRole(target.ID, role.ID);
        Assert.Equal(role.ID, target.RoleID);

        await SetUserRole(target.ID, null);
        Assert.Null(target.RoleID);
    }

    [Fact]
    public async Task SetUserRole_CannotAssignARoleWithRightsTheCallerLacks()
    {
        CallerHolds(Users | Invites);
        EntityRole role = AddRole("Remover", RightEnum.RemoveUsers);
        EntityUser target = AddUser("a@example.com");

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => SetUserRole(target.ID, role.ID));

        Assert.Null(target.RoleID);
    }

    [Fact]
    public async Task SetUserRole_CannotChangeYourOwnRole()
    {
        CallerHolds(Users);
        EntityRole role = AddRole("Helper");

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => SetUserRole(_caller.ID, role.ID));
    }

    [Fact]
    public async Task SetUserRole_UnknownUserOrRole_Throws()
    {
        CallerHolds(Users);
        EntityUser target = AddUser("a@example.com");

        await Assert.ThrowsAsync<UserNotFoundException>(() => SetUserRole(Guid.CreateVersion7(), null));
        await Assert.ThrowsAsync<RoleNotFoundException>(() => SetUserRole(target.ID, Guid.CreateVersion7()));
    }

    [Fact]
    public async Task DefaultRole_CanBeSetWithinTheCallersRights_AndCleared_AndRead()
    {
        CallerHolds(Users | Invites);
        EntityRole role = AddRole("Family", Invites);

        await SetDefaultRole(role.ID);
        Assert.Equal(role.ID, (await new HandlerDefaultRole(_factory).Handle(new(), Token).AsTask()).RoleID);

        await SetDefaultRole(null);
        Assert.Null((await new HandlerDefaultRole(_factory).Handle(new(), Token).AsTask()).RoleID);
    }

    [Fact]
    public async Task DefaultRole_CannotBeARoleWithRightsTheCallerLacks()
    {
        CallerHolds(Users);
        EntityRole role = AddRole("Boss", RightEnum.RemoveUsers);

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => SetDefaultRole(role.ID));

        Assert.Null(_store.ServerSetting.DefaultRoleID);
    }

    [Fact]
    public async Task DefaultRole_UnknownRole_Throws()
    {
        CallerHolds(Users);

        await Assert.ThrowsAsync<RoleNotFoundException>(() => SetDefaultRole(Guid.CreateVersion7()));
    }

    [Fact]
    public async Task UserList_ShowsRoleStateInviterAndSoftRemoveEnd()
    {
        EntityRole role = AddRole("Family");
        EntityUser inviter = AddUser("inviter@example.com", role);
        EntityInvite invite = new() { EmailBound = "a@example.com", CodeHash = "x", CreatedByUserID = inviter.ID, TimeExpires = DateTime.UtcNow.AddDays(1) };
        _store.InviteList.Add(invite);
        EntityUser invited = AddUser("a@example.com");
        invited.InviteID = invite.ID;
        invited.State = UserStateEnum.SoftRemoved;
        invited.TimeRemoved = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        ConfigRegistration config = new() { SoftRemoveGraceDays = 30 };

        List<ResponseUser> list = await new HandlerUserList(_factory, new FakeOptionsMonitor<ConfigRegistration>(config)).Handle(new(), Token).AsTask();

        ResponseUser inviterRow = list.Single(x => x.ID == inviter.ID);
        Assert.Equal("Family", inviterRow.RoleName);
        Assert.Null(inviterRow.InvitedByUserID);
        ResponseUser invitedRow = list.Single(x => x.ID == invited.ID);
        Assert.Equal(inviter.ID, invitedRow.InvitedByUserID);
        Assert.Equal("inviter@example.com", invitedRow.InvitedByEmail);
        Assert.Equal(UserStateEnum.SoftRemoved, invitedRow.State);
        Assert.Equal(new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc), invitedRow.TimeSoftRemoveEnds);
    }

    [Fact]
    public async Task UserList_MarksAdministrators_OnlyWithAVerifiedEmail()
    {
        EntityUser verified = AddUser("owner@example.com");
        verified.IsEmailVerified = true;
        EntityUser unverified = AddUser("owner2@example.com");
        ConfigRegistration config = new() { AdministratorEmailList = ["owner@example.com", "owner2@example.com"] };

        List<ResponseUser> list = await new HandlerUserList(_factory, new FakeOptionsMonitor<ConfigRegistration>(config)).Handle(new(), Token).AsTask();

        Assert.True(list.Single(x => x.ID == verified.ID).IsAdministrator);
        Assert.False(list.Single(x => x.ID == unverified.ID).IsAdministrator);
    }

    #endregion -- Users and the default role --

    #region -- Registration mode --

    [Fact]
    public async Task RegistrationMode_PersistsIt_AndTheReadReturnsOnlyTheMode()
    {
        await new HandlerRegistrationModeSet(_factory).Handle(new(RegistrationModeEnum.InviteOnly), Token).AsTask();

        ResponseRegistrationMode response = await new HandlerRegistrationMode(_factory, new RegistrationPolicy()).Handle(new(), Token).AsTask();

        Assert.Equal(RegistrationModeEnum.InviteOnly, response.Mode);
    }

    [Fact]
    public async Task RegistrationMode_RefusesAValueThatIsNotAMode()
    {
        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => new HandlerRegistrationModeSet(_factory).Handle(new((RegistrationModeEnum)99), Token).AsTask());
    }

    #endregion -- Registration mode --
}
