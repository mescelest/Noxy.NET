using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class UserRemovalModelTest
{
    private const string CallerEmail = "me@example.com";
    private static readonly RightSet CanRemove = new(RightEnum.RemoveUsers, false);

    private static ResponseUser User(UserStateEnum state = UserStateEnum.Active, bool isAdministrator = false, bool isCaller = false)
    {
        return new() { ID = Guid.CreateVersion7(), Email = isCaller ? "ME@example.com" : "a@example.com", State = state, IsAdministrator = isAdministrator };
    }

    [Fact]
    public void ActionsFor_ActiveUser_SoftAndHard()
    {
        Assert.Equal([UserRemovalActionEnum.SoftRemove, UserRemovalActionEnum.HardRemove], UserRemovalModel.ActionsFor(User(), CanRemove));
    }

    [Fact]
    public void ActionsFor_SoftRemoved_RestoreAndHard()
    {
        Assert.Equal([UserRemovalActionEnum.Restore, UserRemovalActionEnum.HardRemove], UserRemovalModel.ActionsFor(User(UserStateEnum.SoftRemoved), CanRemove));
    }

    [Fact]
    public void ActionsFor_HardRemoved_OnlyTheDeletionThatIsDone()
    {
        Assert.Equal([UserRemovalActionEnum.HardRemove], UserRemovalModel.ActionsFor(User(UserStateEnum.HardRemoved), CanRemove));
    }

    [Fact]
    public void ActionsFor_SelfOrAdministrator_StillOffered_TheBlockSaysWhyTheyAreOff()
    {
        Assert.NotEmpty(UserRemovalModel.ActionsFor(User(isCaller: true), CanRemove));
        Assert.NotEmpty(UserRemovalModel.ActionsFor(User(isAdministrator: true), CanRemove));
    }

    [Fact]
    public void ActionsFor_WithoutRemoveUsers_None()
    {
        Assert.Empty(UserRemovalModel.ActionsFor(User(), new(RightEnum.ManageUsers | RightEnum.ManageRoles | RightEnum.ManageInvites, false)));
        Assert.Empty(UserRemovalModel.ActionsFor(User(), RightSet.None));
    }

    [Fact]
    public void ActionsFor_AnAdministratorCaller_IsOfferedTheActions()
    {
        Assert.NotEmpty(UserRemovalModel.ActionsFor(User(), new(RightEnum.None, true)));
    }

    [Fact]
    public void BlockOf_AnotherActiveUser_None()
    {
        Assert.Null(UserRemovalModel.BlockOf(User(), CallerEmail));
        Assert.Null(UserRemovalModel.BlockOf(User(UserStateEnum.SoftRemoved), CallerEmail));
    }

    [Fact]
    public void BlockOf_TheCallersOwnAccount_IsOwn()
    {
        Assert.Equal(UserRemovalBlockEnum.IsOwn, UserRemovalModel.BlockOf(User(isCaller: true), CallerEmail));
    }

    [Fact]
    public void BlockOf_AnAdministrator_IsAdministrator()
    {
        Assert.Equal(UserRemovalBlockEnum.IsAdministrator, UserRemovalModel.BlockOf(User(isAdministrator: true), CallerEmail));
    }

    [Fact]
    public void BlockOf_AnAccountThatIsDeleted_IsDeleted()
    {
        Assert.Equal(UserRemovalBlockEnum.IsDeleted, UserRemovalModel.BlockOf(User(UserStateEnum.HardRemoved), CallerEmail));
    }

    [Fact]
    public void BlockOf_TheCallersOwnAdministratorAccount_IsOwn()
    {
        Assert.Equal(UserRemovalBlockEnum.IsOwn, UserRemovalModel.BlockOf(User(isCaller: true, isAdministrator: true), CallerEmail));
    }
}
