using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.BackgroundServices;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Handlers.Admin;
using Noxy.NET.MediaPlayer.Application.Models.Authentication;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.Shared.Server.Configurations;
using Noxy.NET.Shared.Server.Entities;
using Noxy.NET.Shared.Server.Enums;
using Noxy.NET.Shared.Server.Exceptions;
using Noxy.NET.Shared.Server.Handlers;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class UserRemovalTest
{
    private readonly FakeStore _store = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeRightsService _rights = new();
    private readonly FakeUserDataRemovalService _data = new();
    private readonly FakeUnitOfWorkFactory _factory;
    private readonly EntityUser _caller = new() { Email = "caller@example.com" };

    public UserRemovalTest()
    {
        _factory = new(_store);
        _store.UserList.Add(_caller);
        _rights.RightsMap[_caller.ID] = new(RightEnum.RemoveUsers, false);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private EntityUser AddUser(string email = "target@example.com", UserStateEnum state = UserStateEnum.Active)
    {
        EntityUser user = new() { Email = email, State = state, PasswordHash = "hash", RoleID = Guid.CreateVersion7() };
        _store.UserList.Add(user);
        _store.RefreshTokenList.Add(new() { UserID = user.ID, TokenHash = Guid.NewGuid().ToString(), TimeExpires = _time.Now.UtcDateTime.AddDays(1) });
        return user;
    }

    private Task SoftRemove(Guid id) => new HandlerUserSoftRemove(_factory, _rights, _time).Handle(new(_caller.ID, id), Token).AsTask();
    private Task Restore(Guid id) => new HandlerUserRestore(_factory).Handle(new(id), Token).AsTask();
    private Task HardRemove(Guid id) => new HandlerUserHardRemove(_factory, _rights, _data, _time).Handle(new(_caller.ID, id), Token).AsTask();

    [Fact]
    public async Task SoftRemove_ClosesTheAccount_RevokesTokensAndUnusedInvites_AndKeepsTheData()
    {
        EntityUser target = AddUser();
        EntityInvite unused = new() { EmailBound = "a@example.com", CodeHash = "a", CreatedByUserID = target.ID, TimeExpires = _time.Now.UtcDateTime.AddDays(1) };
        EntityInvite used = new() { EmailBound = "b@example.com", CodeHash = "b", CreatedByUserID = target.ID, TimeExpires = _time.Now.UtcDateTime.AddDays(1), UsedByUserID = Guid.CreateVersion7() };
        _store.InviteList.AddRange([unused, used]);

        await SoftRemove(target.ID);

        Assert.Equal(UserStateEnum.SoftRemoved, target.State);
        Assert.Equal(_time.Now.UtcDateTime, target.TimeRemoved);
        Assert.All(_store.RefreshTokenList.Where(x => x.UserID == target.ID), x => Assert.True(x.IsRevoked));
        Assert.NotNull(unused.TimeRevoked);
        Assert.Null(used.TimeRevoked);
        Assert.Empty(_data.RemovedList);
        Assert.Equal("hash", target.PasswordHash);
    }

    [Fact]
    public async Task SoftRemove_AlreadyRemoved_ChangesNothing()
    {
        EntityUser target = AddUser(state: UserStateEnum.SoftRemoved);
        target.TimeRemoved = _time.Now.UtcDateTime.AddDays(-3);

        await SoftRemove(target.ID);

        Assert.Equal(_time.Now.UtcDateTime.AddDays(-3), target.TimeRemoved);
    }

    [Fact]
    public async Task Restore_ReactivatesASoftRemovedUser_AndClearsTheDate()
    {
        EntityUser target = AddUser(state: UserStateEnum.SoftRemoved);
        target.TimeRemoved = _time.Now.UtcDateTime;

        await Restore(target.ID);

        Assert.Equal(UserStateEnum.Active, target.State);
        Assert.Null(target.TimeRemoved);
        Assert.Equal("hash", target.PasswordHash);
    }

    [Fact]
    public async Task Restore_CannotReviveAHardRemovedUser_AndAnActiveOneIsLeftAlone()
    {
        EntityUser hard = AddUser("hard@example.com", UserStateEnum.HardRemoved);
        EntityUser active = AddUser("active@example.com");

        await Assert.ThrowsAsync<InvalidRoleOperationException>(() => Restore(hard.ID));
        await Restore(active.ID);

        Assert.Equal(UserStateEnum.HardRemoved, hard.State);
        Assert.Equal(UserStateEnum.Active, active.State);
    }

    [Fact]
    public async Task HardRemove_DeletesTheData_AndKeepsOnlyTheRowThatBansTheEmail()
    {
        EntityUser target = AddUser();
        _store.ExternalLoginList.Add(new() { Provider = ExternalLoginProviderEnum.Google, ProviderKey = "sub", UserID = target.ID });

        await HardRemove(target.ID);

        Assert.Equal([target.ID], _data.RemovedList);
        Assert.Equal(UserStateEnum.HardRemoved, target.State);
        Assert.Null(target.PasswordHash);
        Assert.Null(target.RoleID);
        Assert.Equal("target@example.com", target.Email);
        Assert.DoesNotContain(_store.RefreshTokenList, x => x.UserID == target.ID);
        Assert.Single(_store.ExternalLoginList);
    }

    [Fact]
    public async Task HardRemove_FromSoftRemoved_KeepsTheOriginalRemovalDate()
    {
        EntityUser target = AddUser(state: UserStateEnum.SoftRemoved);
        DateTime softAt = _time.Now.UtcDateTime.AddDays(-5);
        target.TimeRemoved = softAt;

        await HardRemove(target.ID);

        Assert.Equal(UserStateEnum.HardRemoved, target.State);
        Assert.Equal(softAt, target.TimeRemoved);
    }

    [Fact]
    public async Task HardRemove_ThenSignUpWithTheSameEmail_IsRefused()
    {
        EntityUser target = AddUser();
        TestRegistration registration = new(_store, _time);
        await HardRemove(target.ID);

        HandlerAuthenticationSignUpProbe probe = new(_store, _time, registration);

        await Assert.ThrowsAsync<AccountBannedException>(() => probe.SignUp(target.Email));
    }

    [Fact]
    public async Task HardRemove_AlreadyHardRemoved_IsANoOp()
    {
        EntityUser target = AddUser(state: UserStateEnum.HardRemoved);

        await HardRemove(target.ID);

        Assert.Empty(_data.RemovedList);
    }

    [Fact]
    public async Task HardRemove_FailureHalfway_LeavesTheAccountShut_AndARepeatFinishesTheJob()
    {
        EntityUser target = AddUser();
        _data.FailCount = 1;

        await Assert.ThrowsAsync<IOException>(() => HardRemove(target.ID));
        Assert.Equal(UserStateEnum.SoftRemoved, target.State);

        await HardRemove(target.ID);

        Assert.Equal(UserStateEnum.HardRemoved, target.State);
        Assert.Equal([target.ID], _data.RemovedList);
    }

    [Fact]
    public async Task Remove_Yourself_IsRefused()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => SoftRemove(_caller.ID));
        await Assert.ThrowsAsync<ForbiddenException>(() => HardRemove(_caller.ID));

        Assert.Equal(UserStateEnum.Active, _caller.State);
    }

    [Fact]
    public async Task Remove_AnAdministrator_IsRefused()
    {
        EntityUser owner = AddUser("owner@example.com");
        _rights.RightsMap[owner.ID] = new(RightSet.All, true);

        await Assert.ThrowsAsync<ForbiddenException>(() => SoftRemove(owner.ID));
        await Assert.ThrowsAsync<ForbiddenException>(() => HardRemove(owner.ID));

        Assert.Equal(UserStateEnum.Active, owner.State);
    }

    [Fact]
    public async Task Remove_AnyoneElse_IsAllowed_EvenAUserWithMoreRights()
    {
        EntityUser admin = AddUser("admin@example.com");
        _rights.RightsMap[admin.ID] = new(RightSet.All & ~RightEnum.RemoveUsers | RightEnum.ManageRoles, false);

        await SoftRemove(admin.ID);

        Assert.Equal(UserStateEnum.SoftRemoved, admin.State);
    }

    [Fact]
    public async Task Remove_UnknownUser_Throws()
    {
        await Assert.ThrowsAsync<UserNotFoundException>(() => SoftRemove(Guid.CreateVersion7()));
        await Assert.ThrowsAsync<UserNotFoundException>(() => HardRemove(Guid.CreateVersion7()));
        await Assert.ThrowsAsync<UserNotFoundException>(() => Restore(Guid.CreateVersion7()));
    }

    private SoftRemoveService CreateService(ConfigRegistration? config = null)
    {
        return new(_factory, _data, new FakeOptionsMonitor<ConfigRegistration>(config ?? new() { SoftRemoveGraceDays = 30 }), Options.Create(new ConfigCleanup()), _time, NullLogger<SoftRemoveService>.Instance);
    }

    [Fact]
    public async Task SoftRemoveService_RemovesOnlyThoseOlderThanTheGracePeriod()
    {
        EntityUser old = AddUser("old@example.com", UserStateEnum.SoftRemoved);
        old.TimeRemoved = _time.Now.UtcDateTime.AddDays(-31);
        EntityUser recent = AddUser("recent@example.com", UserStateEnum.SoftRemoved);
        recent.TimeRemoved = _time.Now.UtcDateTime.AddDays(-5);
        EntityUser active = AddUser("active@example.com");

        await CreateService().RemoveExpired(Token);

        Assert.Equal([old.ID], _data.RemovedList);
        Assert.Equal(UserStateEnum.HardRemoved, old.State);
        Assert.Equal(UserStateEnum.SoftRemoved, recent.State);
        Assert.Equal(UserStateEnum.Active, active.State);
    }

    [Fact]
    public async Task SoftRemoveService_OneFailureDoesNotStopTheOthers_AndIsRetriedNextRun()
    {
        EntityUser first = AddUser("first@example.com", UserStateEnum.SoftRemoved);
        first.TimeRemoved = _time.Now.UtcDateTime.AddDays(-40);
        EntityUser second = AddUser("second@example.com", UserStateEnum.SoftRemoved);
        second.TimeRemoved = _time.Now.UtcDateTime.AddDays(-40);
        _data.FailSet.Add(first.ID);
        SoftRemoveService service = CreateService();

        await service.RemoveExpired(Token);

        Assert.Equal(UserStateEnum.SoftRemoved, first.State);
        Assert.Equal(UserStateEnum.HardRemoved, second.State);

        _data.FailSet.Clear();
        await service.RemoveExpired(Token);

        Assert.Equal(UserStateEnum.HardRemoved, first.State);
    }

    // Signs up through the real handler over the same store, to see what a removed account's email does.
    private sealed class HandlerAuthenticationSignUpProbe(FakeStore store, FakeTimeProvider time, TestRegistration registration)
    {
        public Task SignUp(string email)
        {
            HandlerAuthenticationSignUp handler = new(new FakeUnitOfWorkFactory(store), new FakePasswordHashService(), new FakeTokenService(time), registration.Gate, time);
            return handler.Handle(new(email, "a-long-enough-password"), TestContext.Current.CancellationToken).AsTask();
        }
    }
}
