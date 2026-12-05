using Noxy.NET.MediaPlayer.Application.Handlers.Authentication;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Authentication;

// The four handlers with the real gate: what a registration mode, an invite and a removed account do to sign-up, sign-in and refresh.
public class RegistrationFlowTest
{
    private const string Password = "a-long-enough-password";
    private const string Email = "new@example.com";

    private readonly FakeStore _store = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeGoogleTokenService _google = new();
    private readonly TestRegistration _registration;
    private readonly HandlerAuthenticationSignUp _signUp;
    private readonly HandlerAuthenticationSignIn _signIn;
    private readonly HandlerAuthenticationSignInGoogle _signInGoogle;
    private readonly HandlerAuthenticationRefresh _refresh;

    public RegistrationFlowTest()
    {
        FakeUnitOfWorkFactory factory = new(_store);
        FakeTokenService serviceToken = new(_time);
        FakePasswordHashService passwords = new();

        _registration = new(_store, _time);
        _signUp = new(factory, passwords, serviceToken, _registration.Gate, _time);
        _signIn = new(factory, passwords, serviceToken);
        _signInGoogle = new(factory, _google, serviceToken, _registration.Gate, _time);
        _refresh = new(factory, serviceToken, _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<ResponseAuthentication> SignUp(string email = Email, string? inviteCode = null, string? setupKey = null)
    {
        return _signUp.Handle(new(email, Password, inviteCode, setupKey), Token).AsTask();
    }

    private Task<ResponseAuthentication> Google(string token, string? inviteCode = null)
    {
        return _signInGoogle.Handle(new(token, inviteCode), Token).AsTask();
    }

    private string AddInvite(string email = Email)
    {
        string code = _registration.Codes.NewCode();
        _store.InviteList.Add(new() { EmailBound = email, CodeHash = _registration.Codes.Hash(code), CreatedByUserID = Guid.CreateVersion7(), TimeExpires = _time.Now.UtcDateTime.AddHours(1) });
        return code;
    }

    private void SetMode(RegistrationModeEnum mode)
    {
        _store.ServerSetting.RegistrationMode = mode;
    }

    [Fact]
    public async Task SignUp_Closed_CreatesNothing()
    {
        SetMode(RegistrationModeEnum.Closed);

        await Assert.ThrowsAsync<RegistrationClosedException>(() => SignUp());

        Assert.Empty(_store.UserList);
        Assert.Empty(_store.RefreshTokenList);
    }

    [Fact]
    public async Task SignUp_InviteOnly_WithAValidCode_CreatesTheAccount_ConsumesTheInvite_AndRecordsIt()
    {
        SetMode(RegistrationModeEnum.InviteOnly);
        string code = AddInvite();

        await SignUp(inviteCode: code);

        EntityUser user = Assert.Single(_store.UserList);
        EntityInvite invite = Assert.Single(_store.InviteList);
        Assert.Equal(invite.ID, user.InviteID);
        Assert.Equal(user.ID, invite.UsedByUserID);
    }

    [Fact]
    public async Task SignUp_InviteOnly_TheSameCodeTwice_CreatesOneAccount()
    {
        SetMode(RegistrationModeEnum.InviteOnly);
        string code = AddInvite();
        await SignUp(inviteCode: code);

        await Assert.ThrowsAsync<EmailAlreadyInUseException>(() => SignUp(inviteCode: code));

        Assert.Single(_store.UserList);
    }

    [Fact]
    public async Task SignUp_InviteOnly_LosingTheRaceForTheLastUse_CreatesNoAccount()
    {
        SetMode(RegistrationModeEnum.InviteOnly);
        string code = AddInvite();
        _store.LoseInviteRace = true;

        await Assert.ThrowsAsync<InvalidInviteException>(() => SignUp(inviteCode: code));

        Assert.Empty(_store.UserList);
        Assert.Equal(0, _store.CommitCount);
    }

    [Fact]
    public async Task SignUp_InviteOnly_NoCode_Throws()
    {
        SetMode(RegistrationModeEnum.InviteOnly);

        await Assert.ThrowsAsync<InviteRequiredException>(() => SignUp());

        Assert.Empty(_store.UserList);
    }

    [Fact]
    public async Task SignUp_Open_GivesTheDefaultRole()
    {
        EntityRole role = new() { Name = "Family", Rights = RightEnum.ManageInvites };
        _store.RoleList.Add(role);
        _store.ServerSetting.DefaultRoleID = role.ID;

        await SignUp();

        Assert.Equal(role.ID, Assert.Single(_store.UserList).RoleID);
    }

    [Fact]
    public async Task SignUp_AdministratorEmail_WithoutKey_CreatesNothing()
    {
        await Assert.ThrowsAsync<SetupKeyRequiredException>(() => SignUp(TestRegistration.OwnerEmail));

        Assert.Empty(_store.UserList);
    }

    [Fact]
    public async Task SignUp_AdministratorEmail_WithTheKey_CreatesAVerifiedAccount_EvenWhenClosed()
    {
        SetMode(RegistrationModeEnum.Closed);

        await SignUp(TestRegistration.OwnerEmail, setupKey: TestRegistration.SetupKey);

        EntityUser user = Assert.Single(_store.UserList);
        Assert.True(user.IsEmailVerified);
        Assert.Null(user.RoleID);
    }

    [Theory]
    [InlineData(UserStateEnum.SoftRemoved)]
    [InlineData(UserStateEnum.HardRemoved)]
    public async Task SignUp_WithTheEmailOfARemovedAccount_IsBanned_InEveryMode(UserStateEnum state)
    {
        _store.UserList.Add(new() { Email = Email, State = state });

        foreach (RegistrationModeEnum mode in Enum.GetValues<RegistrationModeEnum>())
        {
            SetMode(mode);
            await Assert.ThrowsAsync<AccountBannedException>(() => SignUp());
        }
    }

    [Fact]
    public async Task SignIn_RemovedUser_FailsLikeAWrongPassword()
    {
        await SignUp();
        _store.UserList.Single().State = UserStateEnum.SoftRemoved;

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => _signIn.Handle(new(Email, Password), Token).AsTask());
    }

    [Fact]
    public async Task Refresh_RemovedUser_Fails()
    {
        ResponseAuthentication response = await SignUp();
        _store.UserList.Single().State = UserStateEnum.HardRemoved;

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => _refresh.Handle(new(response.RefreshToken), Token).AsTask());
    }

    [Fact]
    public async Task Google_NewAccount_Closed_Throws()
    {
        SetMode(RegistrationModeEnum.Closed);
        _google.Register("token", new("sub-1", Email, true));

        await Assert.ThrowsAsync<RegistrationClosedException>(() => Google("token"));

        Assert.Empty(_store.UserList);
    }

    [Fact]
    public async Task Google_NewAccount_InviteOnly_NeedsACode_ForThatEmail()
    {
        SetMode(RegistrationModeEnum.InviteOnly);
        _google.Register("token", new("sub-1", Email, true));
        string forOther = AddInvite("other@example.com");

        await Assert.ThrowsAsync<InviteRequiredException>(() => Google("token"));
        await Assert.ThrowsAsync<InvalidInviteException>(() => Google("token", forOther));
        Assert.Empty(_store.UserList);

        string code = AddInvite();
        await Google("token", code);

        EntityUser user = Assert.Single(_store.UserList);
        Assert.True(user.IsEmailVerified);
        Assert.Equal(user.ID, _store.InviteList.Single(x => x.EmailBound == Email).UsedByUserID);
    }

    [Fact]
    public async Task Google_Administrator_SignsUpInAnyMode_WithoutAKey()
    {
        SetMode(RegistrationModeEnum.Closed);
        _google.Register("token", new("sub-owner", TestRegistration.OwnerEmail, true));

        await Google("token");

        Assert.True(Assert.Single(_store.UserList).IsEmailVerified);
    }

    [Fact]
    public async Task Google_ExistingLogin_SignsInWithoutAnInvite_InAnyMode()
    {
        _google.Register("token", new("sub-1", Email, true));
        await Google("token");

        SetMode(RegistrationModeEnum.Closed);
        await Google("token");

        Assert.Single(_store.UserList);
    }

    [Fact]
    public async Task Google_ExistingLogin_OfARemovedUser_IsBanned()
    {
        _google.Register("token", new("sub-1", Email, true));
        await Google("token");
        _store.UserList.Single().State = UserStateEnum.SoftRemoved;

        await Assert.ThrowsAsync<AccountBannedException>(() => Google("token"));
    }

    [Fact]
    public async Task Google_NewLogin_OnARemovedAccountsEmail_IsBanned()
    {
        _store.UserList.Add(new() { Email = Email, IsEmailVerified = true, State = UserStateEnum.HardRemoved });
        _google.Register("token", new("sub-new", Email, true));

        await Assert.ThrowsAsync<AccountBannedException>(() => Google("token"));
    }

    [Fact]
    public async Task Google_LinkingToAnExistingVerifiedAccount_IsNotGated()
    {
        SetMode(RegistrationModeEnum.Closed);
        _store.UserList.Add(new() { Email = Email, IsEmailVerified = true });
        _google.Register("token", new("sub-1", Email, true));

        await Google("token");

        Assert.Single(_store.UserList);
        Assert.Single(_store.ExternalLoginList);
    }
}
