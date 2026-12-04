using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class UserRemovalModelTest
{
    private const string CallerEmail = "me@example.com";
    private static readonly RightSet CanRemove = new(RightEnum.RemoveUsers, false);

    private static ResponseUser User(UserStateEnum state = UserStateEnum.Active, bool isSuperAdmin = false, bool isCaller = false)
    {
        return new() { ID = Guid.CreateVersion7(), Email = isCaller ? "ME@example.com" : "a@example.com", State = state, IsSuperAdmin = isSuperAdmin };
    }

    [Fact]
    public void ActionsFor_ActiveUser_SoftAndHard()
    {
        Assert.Equal([UserRemovalActionEnum.SoftRemove, UserRemovalActionEnum.HardRemove], UserRemovalModel.ActionsFor(User(), CallerEmail, CanRemove));
    }

    [Fact]
    public void ActionsFor_SoftRemoved_RestoreAndHard()
    {
        Assert.Equal([UserRemovalActionEnum.Restore, UserRemovalActionEnum.HardRemove], UserRemovalModel.ActionsFor(User(UserStateEnum.SoftRemoved), CallerEmail, CanRemove));
    }

    [Fact]
    public void ActionsFor_HardRemoved_None()
    {
        Assert.Empty(UserRemovalModel.ActionsFor(User(UserStateEnum.HardRemoved), CallerEmail, CanRemove));
    }

    [Fact]
    public void ActionsFor_SelfOrSuperAdmin_None()
    {
        Assert.Empty(UserRemovalModel.ActionsFor(User(isCaller: true), CallerEmail, CanRemove));
        Assert.Empty(UserRemovalModel.ActionsFor(User(isSuperAdmin: true), CallerEmail, CanRemove));
    }

    [Fact]
    public void ActionsFor_WithoutRemoveUsers_None()
    {
        Assert.Empty(UserRemovalModel.ActionsFor(User(), CallerEmail, new(RightEnum.ManageUsers | RightEnum.ManageRoles | RightEnum.ManageInvites, false)));
        Assert.Empty(UserRemovalModel.ActionsFor(User(), CallerEmail, RightSet.None));
    }

    [Fact]
    public void ActionsFor_ASuperAdminCaller_CanRemoveOthers()
    {
        Assert.NotEmpty(UserRemovalModel.ActionsFor(User(), CallerEmail, new(RightEnum.None, true)));
    }
}
