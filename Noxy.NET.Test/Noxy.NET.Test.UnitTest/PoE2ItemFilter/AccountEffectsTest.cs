using Noxy.NET.PoE2ItemFilter.Presentation.Features.Account;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class AccountEffectsTest
{
    private readonly FakeAccountStorage _storage = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FakeAccountSession _session;
    private readonly AccountEffects _effects;

    public AccountEffectsTest()
    {
        _session = new(_storage);
        _effects = new(_session, _session, _storage, _session);
    }

    private Task SignIn() => _effects.HandleSignIn(new("http://server", "me@example.com", "password"), _dispatcher);

    private IEnumerable<T> Dispatched<T>() => _dispatcher.DispatchedList.OfType<T>();

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 5)]
    public async Task SignIn_WithNothingOnTheDevice_TakesTheServersLibrary(int local, int server)
    {
        _session.Counts = new(local, server);

        await SignIn();

        Assert.Equal(["SignIn", "Flush", "Link False"], _session.CallList);
        Assert.Single(Dispatched<LibraryLoadAction>());
        Assert.Empty(Dispatched<AccountLinkChoiceAction>());
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(3, 5)]
    public async Task SignIn_WithALibraryOnTheDevice_AsksFirst(int local, int server)
    {
        _session.Counts = new(local, server);

        await SignIn();

        Assert.Equal(["SignIn"], _session.CallList);
        Assert.Equal(new(local, server), Assert.Single(Dispatched<AccountLinkChoiceAction>()).Counts);
        Assert.Empty(Dispatched<LibraryLoadAction>());
    }

    [Fact]
    public async Task SyncNow_BeforeTheChoiceWasMade_AsksAgain()
    {
        _storage.Data = new("http://server", "me@example.com", "token", false);
        _session.Counts = new(3, 5);

        await _effects.HandleSyncNow(new(), _dispatcher);

        Assert.Single(Dispatched<AccountLinkChoiceAction>());
        Assert.Empty(Dispatched<LibraryLoadAction>());
    }

    [Fact]
    public async Task SignInWithGoogle_TakesTheServersLibrary()
    {
        await _effects.HandleSignInGoogle(new("http://server", null), _dispatcher);

        Assert.Equal(["SignInWithGoogle", "Flush", "Link False"], _session.CallList);
    }

    [Fact]
    public async Task SignInWithGoogle_Closed_SignsNothingIn()
    {
        _session.IsGoogleClosed = true;

        await _effects.HandleSignInGoogle(new("http://server", null), _dispatcher);

        Assert.Empty(_session.CallList);
        Assert.Null(Assert.Single(Dispatched<AccountLoadedAction>()).Data);
    }

    [Fact]
    public async Task SignIn_Refused_SaysWhy()
    {
        _session.Failure = "Wrong password.";

        await SignIn();

        Assert.Equal("Wrong password.", Assert.Single(Dispatched<AccountFailedAction>()).Message);
    }

    [Fact]
    public async Task Link_WritesWhatIsWaitingFirst_ThenReads()
    {
        _storage.Data = new("http://server", "me@example.com", "token", false);

        await _effects.HandleLink(new(true), _dispatcher);

        Assert.Equal(["Flush", "Link True"], _session.CallList);
        Assert.Single(Dispatched<LibraryLoadAction>());
    }

    [Fact]
    public async Task SignOut_WritesWhatIsWaitingFirst()
    {
        _storage.Data = new("http://server", "me@example.com", "token", true);

        await _effects.HandleSignOut(new(), _dispatcher);

        Assert.Equal(["Flush", "SignOut"], _session.CallList);
        Assert.False(Assert.Single(Dispatched<AccountLoadedAction>()).Data!.IsSignedIn);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, null)]
    [InlineData(true, "Too many requests.")]
    public async Task InviteCreate_AlwaysSaysWhenItIsOver(bool isOwner, string? failure)
    {
        _session.IsOwner = isOwner;
        _session.Failure = failure;

        await _effects.HandleInviteCreate(new("friend@example.com", 60), _dispatcher);

        Assert.Single(Dispatched<InviteFinishedAction>());
    }

    // Sending the mail takes a while: the form is closed meanwhile, and the code of the invite before is not left there to be passed on.
    [Fact]
    public void InviteCreate_IsInvitingUntilItIsOver_AndDropsTheCodeBefore()
    {
        ResponseInviteCreated before = new() { ID = Guid.NewGuid(), Code = "OLD", TimeExpires = DateTime.UtcNow };
        AccountState state = new() { Problem = "Old problem.", Owner = new([], new() { ExpiryMinutesList = [60], DefaultMinutes = 60 }, before) };

        AccountState inviting = AccountReducers.ReduceInviteCreate(state, new("friend@example.com", 60));

        Assert.True(inviting.IsInviting);
        Assert.Null(inviting.Problem);
        Assert.Null(inviting.Owner!.Created);
        Assert.False(AccountReducers.ReduceInviteFinished(inviting).IsInviting);
    }

    [Fact]
    public async Task Load_OnlyTheOwnerGetsInvites()
    {
        _storage.Data = new("http://server", "me@example.com", "token", true);

        await _effects.HandleLoad(new(), _dispatcher);
        Assert.Empty(Dispatched<AccountOwnerLoadedAction>());

        _session.IsOwner = true;
        await _effects.HandleLoad(new(), _dispatcher);
        Assert.Single(Dispatched<AccountOwnerLoadedAction>());
    }

    [Fact]
    public async Task SignIn_WithoutAccess_TouchesNoLibrary()
    {
        _session.HasAccess = false;
        _session.IsOwner = true;

        await SignIn();

        Assert.Equal(["SignIn"], _session.CallList);
        Assert.False(Assert.Single(Dispatched<AccessLoadedAction>()).Access.HasAccess);
        Assert.Empty(Dispatched<AccountOwnerLoadedAction>());
    }

    [Fact]
    public async Task ACodeThatGivesAccess_GoesOnToTheLibrary()
    {
        _storage.Data = new("http://server", "me@example.com", "token", false);
        _session.HasAccess = false;

        await _effects.HandleCodeRedeem(new("CODE"), _dispatcher);

        Assert.Equal(["Redeem CODE", "Flush", "Link False"], _session.CallList);
    }

    [Fact]
    public async Task AskingForAccess_SaysItIsWaiting()
    {
        _session.HasAccess = false;

        await _effects.HandleAccessRequest(new(), _dispatcher);

        Assert.True(Assert.Single(Dispatched<AccessLoadedAction>()).Access.IsRequested);
    }
}
