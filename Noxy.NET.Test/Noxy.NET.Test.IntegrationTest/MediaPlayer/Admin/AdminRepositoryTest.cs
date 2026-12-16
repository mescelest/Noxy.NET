using Microsoft.EntityFrameworkCore;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.Shared.Server.Entities;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class AdminRepositoryTest : IDisposable
{
    private readonly DatabaseFixture _fixture = new();
    private readonly DateTime _now = new(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

    public void Dispose()
    {
        _fixture.Dispose();
    }

    private async Task<EntityUser> AddUser(string email = "user@example.com", Guid? roleID = null)
    {
        EntityUser user = new() { Email = email, RoleID = roleID };
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        uow.Authentication.AddUser(user);
        await uow.Commit(TestContext.Current.CancellationToken);
        return user;
    }

    private async Task<EntityRole> AddRole(string name, RightEnum rights = RightEnum.None)
    {
        EntityRole role = new() { Name = name, Rights = rights };
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        uow.Admin.AddRole(role);
        await uow.Commit(TestContext.Current.CancellationToken);
        return role;
    }

    private async Task<EntityInvite> AddInvite(Guid creatorID, DateTime? expires = null, string email = "new@example.com", string codeHash = "hash")
    {
        EntityInvite invite = new() { EmailBound = email, CodeHash = codeHash, CreatedByUserID = creatorID, TimeExpires = expires ?? _now.AddDays(1) };
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        uow.Admin.AddInvite(invite);
        await uow.Commit(TestContext.Current.CancellationToken);
        return invite;
    }

    [Fact]
    public async Task GetServerSetting_ReturnsClosedWithNoRole_WhenNothingSaved()
    {
        // The fixture opens the server for the other tests; this one is about a database where nothing was saved.
        await using (DataContext context = _fixture.CreateContext())
        {
            await context.ServerSetting.ExecuteDeleteAsync(TestContext.Current.CancellationToken);
        }

        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        EntityServerSetting setting = await uow.Admin.GetServerSetting(TestContext.Current.CancellationToken);

        Assert.Equal(RegistrationModeEnum.Closed, setting.RegistrationMode);
        Assert.Null(setting.DefaultRoleID);
    }

    [Fact]
    public async Task SetRegistrationMode_ThenGet_ReturnsIt_AndKeepsTheDefaultRole()
    {
        EntityRole role = await AddRole("Family");
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        await uow.Admin.SetDefaultRole(role.ID, TestContext.Current.CancellationToken);

        await uow.Admin.SetRegistrationMode(RegistrationModeEnum.InviteOnly, TestContext.Current.CancellationToken);

        EntityServerSetting setting = await uow.Admin.GetServerSetting(TestContext.Current.CancellationToken);
        Assert.Equal(RegistrationModeEnum.InviteOnly, setting.RegistrationMode);
        Assert.Equal(role.ID, setting.DefaultRoleID);
    }

    [Fact]
    public async Task SetDefaultRole_ToNull_ClearsIt()
    {
        EntityRole role = await AddRole("Family");
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        await uow.Admin.SetDefaultRole(role.ID, TestContext.Current.CancellationToken);

        await uow.Admin.SetDefaultRole(null, TestContext.Current.CancellationToken);

        Assert.Null((await uow.Admin.GetServerSetting(TestContext.Current.CancellationToken)).DefaultRoleID);
    }

    [Fact]
    public async Task Role_AddFindUpdateDelete()
    {
        EntityRole role = await AddRole("Helper", RightEnum.ManageInvites);
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        EntityRole? found = await uow.Admin.FindRole(role.ID, TestContext.Current.CancellationToken);
        Assert.NotNull(found);
        Assert.Equal("Helper", found.Name);
        Assert.Equal(RightEnum.ManageInvites, found.Rights);

        found.Name = "Admin helper";
        found.Rights = RightEnum.ManageInvites | RightEnum.ManageUsers;
        Assert.True(await uow.Admin.TryUpdateRole(found, TestContext.Current.CancellationToken));

        EntityRole updated = Assert.Single(await uow.Admin.GetRoleList(TestContext.Current.CancellationToken));
        Assert.Equal("Admin helper", updated.Name);
        Assert.Equal(RightEnum.ManageInvites | RightEnum.ManageUsers, updated.Rights);

        await uow.Admin.DeleteRole(role.ID, TestContext.Current.CancellationToken);
        Assert.Empty(await uow.Admin.GetRoleList(TestContext.Current.CancellationToken));
        Assert.False(await uow.Admin.TryUpdateRole(updated, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RoleNameExists_IgnoresCase_AndExcludesItself()
    {
        EntityRole role = await AddRole("Family");
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        Assert.True(await uow.Admin.RoleNameExists("  FAMILY ", null, TestContext.Current.CancellationToken));
        Assert.False(await uow.Admin.RoleNameExists("family", role.ID, TestContext.Current.CancellationToken));
        Assert.False(await uow.Admin.RoleNameExists("Friends", null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AddRole_WithATakenNameIgnoringCase_Fails()
    {
        await AddRole("Family");

        await Assert.ThrowsAsync<RoleNameInUseException>(() => AddRole("FAMILY"));
    }

    [Fact]
    public async Task DeleteRole_Refused_WhileAUserHasIt()
    {
        EntityRole role = await AddRole("Family");
        await AddUser(roleID: role.ID);
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        Assert.Equal(1, await uow.Admin.CountUsersWithRole(role.ID, TestContext.Current.CancellationToken));
        await Assert.ThrowsAnyAsync<Exception>(() => uow.Admin.DeleteRole(role.ID, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SetUserRole_AndState_AreSaved()
    {
        EntityRole role = await AddRole("Family");
        EntityUser user = await AddUser();
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        await uow.Admin.SetUserRole(user.ID, role.ID, TestContext.Current.CancellationToken);
        await uow.Admin.SetUserState(user.ID, UserStateEnum.SoftRemoved, _now, TestContext.Current.CancellationToken);

        EntityUser saved = Assert.Single(await uow.Admin.GetUserList(TestContext.Current.CancellationToken));
        Assert.Equal(role.ID, saved.RoleID);
        Assert.Equal(UserStateEnum.SoftRemoved, saved.State);
        Assert.Equal(_now, saved.TimeRemoved);
    }

    [Fact]
    public async Task TryConsumeInvite_WorksOnce_AndNotWhenExpiredOrRevoked()
    {
        EntityUser creator = await AddUser();
        EntityInvite invite = await AddInvite(creator.ID, codeHash: "a");
        EntityInvite expired = await AddInvite(creator.ID, _now.AddMinutes(-1), codeHash: "b");
        EntityInvite revoked = await AddInvite(creator.ID, codeHash: "c");
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        Guid userID = Guid.CreateVersion7();
        await uow.Admin.TryRevokeInvite(revoked.ID, _now, TestContext.Current.CancellationToken);

        Assert.True(await uow.Admin.TryConsumeInvite(invite.ID, userID, _now, TestContext.Current.CancellationToken));
        Assert.False(await uow.Admin.TryConsumeInvite(invite.ID, Guid.CreateVersion7(), _now, TestContext.Current.CancellationToken));
        Assert.False(await uow.Admin.TryConsumeInvite(expired.ID, userID, _now, TestContext.Current.CancellationToken));
        Assert.False(await uow.Admin.TryConsumeInvite(revoked.ID, userID, _now, TestContext.Current.CancellationToken));
        Assert.Equal(userID, (await uow.Admin.FindInvite(invite.ID, TestContext.Current.CancellationToken))!.UsedByUserID);
    }

    [Fact]
    public async Task TryConsumeInvite_FromTwoUnitsOfWork_OnlyOneWins()
    {
        EntityUser creator = await AddUser();
        EntityInvite invite = await AddInvite(creator.ID);
        await using IUnitOfWork first = _fixture.UoWFactory.Create();
        await using IUnitOfWork second = _fixture.UoWFactory.Create();

        bool[] resultList = await Task.WhenAll(
            first.Admin.TryConsumeInvite(invite.ID, Guid.CreateVersion7(), _now, TestContext.Current.CancellationToken),
            second.Admin.TryConsumeInvite(invite.ID, Guid.CreateVersion7(), _now, TestContext.Current.CancellationToken));

        Assert.Equal(1, resultList.Count(x => x));
    }

    [Fact]
    public async Task TryRevokeInvite_OnlyWhileWaiting()
    {
        EntityUser creator = await AddUser();
        EntityInvite invite = await AddInvite(creator.ID);
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        Assert.True(await uow.Admin.TryRevokeInvite(invite.ID, _now, TestContext.Current.CancellationToken));
        Assert.False(await uow.Admin.TryRevokeInvite(invite.ID, _now, TestContext.Current.CancellationToken));
        Assert.Equal(InviteStatusEnum.Revoked, (await uow.Admin.FindInvite(invite.ID, TestContext.Current.CancellationToken))!.StatusAt(_now));
    }

    [Fact]
    public async Task RevokeUnusedInvitesOf_LeavesUsedOnesAndOthers()
    {
        EntityUser creator = await AddUser();
        EntityUser other = await AddUser("other@example.com");
        EntityInvite unused = await AddInvite(creator.ID, codeHash: "a");
        EntityInvite used = await AddInvite(creator.ID, codeHash: "b");
        EntityInvite theirs = await AddInvite(other.ID, codeHash: "c");
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        await uow.Admin.TryConsumeInvite(used.ID, Guid.CreateVersion7(), _now, TestContext.Current.CancellationToken);

        await uow.Admin.RevokeUnusedInvitesOf(creator.ID, _now, TestContext.Current.CancellationToken);

        Assert.Equal(InviteStatusEnum.Revoked, (await uow.Admin.FindInvite(unused.ID, TestContext.Current.CancellationToken))!.StatusAt(_now));
        Assert.Equal(InviteStatusEnum.Used, (await uow.Admin.FindInvite(used.ID, TestContext.Current.CancellationToken))!.StatusAt(_now));
        Assert.Equal(InviteStatusEnum.Waiting, (await uow.Admin.FindInvite(theirs.ID, TestContext.Current.CancellationToken))!.StatusAt(_now));
    }

    [Fact]
    public async Task FindInviteByCodeHash_FindsOnlyTheMatch()
    {
        EntityUser creator = await AddUser();
        EntityInvite invite = await AddInvite(creator.ID, codeHash: "abc");
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        Assert.Equal(invite.ID, (await uow.Admin.FindInviteByCodeHash("abc", TestContext.Current.CancellationToken))!.ID);
        Assert.Null(await uow.Admin.FindInviteByCodeHash("other", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetSoftRemovedBefore_ReturnsOnlyOldEnough()
    {
        EntityUser old = await AddUser("old@example.com");
        EntityUser recent = await AddUser("recent@example.com");
        EntityUser active = await AddUser("active@example.com");
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        await uow.Admin.SetUserState(old.ID, UserStateEnum.SoftRemoved, _now.AddDays(-40), TestContext.Current.CancellationToken);
        await uow.Admin.SetUserState(recent.ID, UserStateEnum.SoftRemoved, _now.AddDays(-5), TestContext.Current.CancellationToken);

        List<Guid> idList = await uow.Admin.GetSoftRemovedBefore(_now.AddDays(-30), TestContext.Current.CancellationToken);

        Assert.Equal([old.ID], idList);
        Assert.DoesNotContain(active.ID, idList);
    }
}
