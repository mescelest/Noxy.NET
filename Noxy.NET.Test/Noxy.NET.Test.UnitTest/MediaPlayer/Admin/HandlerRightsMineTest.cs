using Noxy.NET.MediaPlayer.Application.Handlers.Admin;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.Shared.Server.Entities;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Admin;

public class HandlerRightsMineTest
{
    private readonly FakeStore _store = new();
    private readonly FakeRightsService _rights = new();
    private readonly HandlerRightsMine _handler;

    public HandlerRightsMineTest()
    {
        _handler = new(new FakeUnitOfWorkFactory(_store), _rights);
    }

    [Fact]
    public async Task ReturnsTheRightsEmailAndRoleName()
    {
        EntityRole role = new() { Name = "Helper", Rights = RightEnum.ManageInvites };
        EntityUser user = new() { Email = "user@example.com", RoleID = role.ID };
        _store.RoleList.Add(role);
        _store.UserList.Add(user);
        _rights.RightsMap[user.ID] = new(RightEnum.ManageInvites, false);

        ResponseMyRights response = await _handler.Handle(new(user.ID), TestContext.Current.CancellationToken).AsTask();

        Assert.Equal((int)RightEnum.ManageInvites, response.Rights);
        Assert.False(response.IsAdministrator);
        Assert.Equal("user@example.com", response.Email);
        Assert.Equal("Helper", response.RoleName);
    }

    [Fact]
    public async Task ForAnAdministrator_SaysSo_AndHasNoRoleName()
    {
        EntityUser user = new() { Email = "owner@example.com" };
        _store.UserList.Add(user);
        _rights.RightsMap[user.ID] = new(RightEnum.ManageInvites | RightEnum.ManageUsers, true);

        ResponseMyRights response = await _handler.Handle(new(user.ID), TestContext.Current.CancellationToken).AsTask();

        Assert.True(response.IsAdministrator);
        Assert.Null(response.RoleName);
    }

    [Fact]
    public async Task UnknownUser_Throws()
    {
        await Assert.ThrowsAsync<UserNotFoundException>(() => _handler.Handle(new(Guid.CreateVersion7()), TestContext.Current.CancellationToken).AsTask());
    }
}
