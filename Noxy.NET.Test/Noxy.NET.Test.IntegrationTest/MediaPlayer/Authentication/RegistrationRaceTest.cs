using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Persistence;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

public class RegistrationRaceTest : IDisposable
{
    private const string Password = "a-long-enough-password";
    private const string Email = "new@example.com";

    private readonly DatabaseFixture _fixture = new();

    public void Dispose()
    {
        _fixture.Dispose();
    }

    private async Task<string> AddInvite()
    {
        EntityUser creator = new() { Email = "creator@example.com" };
        string code = _fixture.InviteCodes.NewCode();
        EntityInvite invite = new() { EmailBound = Email, CodeHash = _fixture.InviteCodes.Hash(code), CreatedByUserID = creator.ID, TimeExpires = _fixture.Time.Now.UtcDateTime.AddHours(1) };

        await using IUnitOfWork uow = _fixture.UoWFactory.Create();
        uow.Authentication.AddUser(creator);
        uow.Admin.AddInvite(invite);
        await uow.Commit(TestContext.Current.CancellationToken);
        return code;
    }

    [Fact]
    public async Task TheSameInviteUsedByTwoSignUpsAtOnce_CreatesOneAccount()
    {
        _fixture.SetRegistrationMode(RegistrationModeEnum.InviteOnly);
        string code = await AddInvite();

        // Same email: only the invite stops the second one, not the unique email.
        Task first = _fixture.SignUp.Handle(new(Email, Password, code), TestContext.Current.CancellationToken).AsTask();
        Task second = _fixture.SignUp.Handle(new("other-" + Email, Password, code), TestContext.Current.CancellationToken).AsTask();

        List<Exception> failureList = [];
        foreach (Task task in new[] { first, second })
        {
            try
            {
                await task;
            }
            catch (Exception exception)
            {
                failureList.Add(exception);
            }
        }

        Assert.Single(failureList);
        Assert.IsType<InvalidInviteException>(failureList[0]);
        await using DataContext context = _fixture.CreateContext();
        Assert.Equal(1, context.User.Count(x => x.InviteID != null));
    }
}
