using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class RegistrationPolicyTest : IDisposable
{
    private readonly DatabaseFixture _fixture = new();
    private readonly RegistrationPolicy _policy = new();

    public void Dispose()
    {
        _fixture.Dispose();
    }

    [Fact]
    public async Task GetMode_ReturnsTheSavedMode()
    {
        _fixture.SetRegistrationMode(RegistrationModeEnum.InviteOnly);
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        Assert.Equal(RegistrationModeEnum.InviteOnly, await _policy.GetMode(uow, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetDefaultRoleID_ReturnsTheSavedRole()
    {
        EntityRole role = new() { Name = "Member" };
        await using (IUnitOfWork uow = _fixture.UoWFactory.Create())
        {
            uow.Admin.AddRole(role);
            await uow.Commit(TestContext.Current.CancellationToken);
            await uow.Admin.SetDefaultRole(role.ID, TestContext.Current.CancellationToken);
        }

        await using IUnitOfWork read = _fixture.UoWFactory.Create();
        Assert.Equal(role.ID, await _policy.GetDefaultRoleID(read, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetDefaultRoleID_ReturnsNone_WhenNothingIsSaved()
    {
        await using IUnitOfWork uow = _fixture.UoWFactory.Create();

        Assert.Null(await _policy.GetDefaultRoleID(uow, TestContext.Current.CancellationToken));
    }
}
