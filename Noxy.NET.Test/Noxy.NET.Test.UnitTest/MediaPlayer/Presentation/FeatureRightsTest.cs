using Noxy.NET.Shared.Accounts;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.Rights;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class FeatureRightsTest
{
    private readonly FakeAdminService _admin = new();
    private readonly FakeDispatcher _dispatcher = new();
    private readonly FakeState<FeatureRightsState> _state = new(new());
    private readonly FakeLogger<FeatureRightsEffects> _logger = new();
    private readonly FeatureRightsEffects _effects;

    public FeatureRightsTest()
    {
        _effects = new(_admin, _state, _logger);
    }

    private static FeatureRightsState Loaded(RightEnum rights, bool isAdministrator, RegistrationModeEnum mode)
    {
        return FeatureRightsReducers.ReduceLoaded(new(), new(new(rights, isAdministrator), "me@example.com", "Helper", mode));
    }

    [Fact]
    public void State_ShowInviteButton_OnlyInInviteOnlyAndWithTheRight()
    {
        Assert.True(Loaded(RightEnum.ManageInvites, false, RegistrationModeEnum.InviteOnly).ShowInviteButton);
        Assert.False(Loaded(RightEnum.ManageInvites, false, RegistrationModeEnum.Open).ShowInviteButton);
        Assert.False(Loaded(RightEnum.ManageInvites, false, RegistrationModeEnum.Closed).ShowInviteButton);
        Assert.False(Loaded(RightEnum.ManageUsers, false, RegistrationModeEnum.InviteOnly).ShowInviteButton);
        Assert.True(Loaded(RightEnum.None, true, RegistrationModeEnum.InviteOnly).ShowInviteButton);
    }

    [Fact]
    public void State_ShowAdminButton_FollowsThePanelRight()
    {
        Assert.False(Loaded(RightEnum.ManageInvites, false, RegistrationModeEnum.InviteOnly).ShowAdminButton);
        Assert.True(Loaded(RightEnum.RemoveUsers, false, RegistrationModeEnum.InviteOnly).ShowAdminButton);
        Assert.True(Loaded(RightEnum.None, true, RegistrationModeEnum.Closed).ShowAdminButton);
    }

    [Fact]
    public void State_Initially_ShowsNothing()
    {
        FeatureRightsState state = new();

        Assert.False(state.IsLoaded);
        Assert.False(state.ShowAdminButton);
        Assert.False(state.ShowInviteButton);
    }

    [Fact]
    public void Reducer_Loaded_SetsRights()
    {
        FeatureRightsState state = Loaded(RightEnum.ManageUsers, false, RegistrationModeEnum.Open);

        Assert.True(state.IsLoaded);
        Assert.True(state.Rights.Has(RightEnum.ManageUsers));
        Assert.False(state.IsAdministrator);
        Assert.Equal("me@example.com", state.Email);
        Assert.Equal("Helper", state.RoleName);
        Assert.Equal(RegistrationModeEnum.Open, state.Mode);
    }

    [Fact]
    public void Reducer_SignOut_Clears()
    {
        FeatureRightsState state = Loaded(RightEnum.ManageUsers, true, RegistrationModeEnum.Open);

        FeatureRightsState cleared = FeatureRightsReducers.ReduceSessionChanged(state, new(false, false, false, false, true));

        Assert.False(cleared.IsLoaded);
        Assert.False(cleared.ShowAdminButton);
        Assert.Equal(RightSet.None, cleared.Rights);
    }

    [Fact]
    public void Reducer_OfflineWithAStoredSession_KeepsTheRights()
    {
        FeatureRightsState state = Loaded(RightEnum.ManageUsers, false, RegistrationModeEnum.Open);

        FeatureRightsState kept = FeatureRightsReducers.ReduceSessionChanged(state, new(false, true, true, true, true));

        Assert.Same(state, kept);
    }

    [Fact]
    public async Task Effect_Load_CallsBothEndpoints_AndDispatchesWhatTheyAnswer()
    {
        _admin.MyRights = new() { Rights = 2, IsAdministrator = false, Email = "a@example.com", RoleName = "Mods" };
        _admin.Mode = RegistrationModeEnum.InviteOnly;

        await _effects.Load(new(), _dispatcher);

        Assert.Contains("GetMyRights", _admin.CallList);
        Assert.Contains("GetRegistrationMode", _admin.CallList);
        ActionRightsLoaded loaded = Assert.Single(_dispatcher.Of<ActionRightsLoaded>());
        Assert.True(loaded.Rights.Has(RightEnum.ManageUsers));
        Assert.Equal("Mods", loaded.RoleName);
        Assert.Equal(RegistrationModeEnum.InviteOnly, loaded.Mode);
    }

    [Fact]
    public async Task Effect_Load_KeepsTheStateOnFailure_AndDoesNotThrow()
    {
        _admin.Failure = new HttpRequestException("down");

        await _effects.Load(new(), _dispatcher);

        Assert.Empty(_dispatcher.Of<ActionRightsLoaded>());
    }

    [Fact]
    public async Task Effect_SignedIn_LoadsWhenNotLoaded()
    {
        await _effects.LoadOnSignIn(new(true, true, false, false, true), _dispatcher);

        Assert.Single(_dispatcher.Of<ActionRightsLoad>());
    }

    [Fact]
    public async Task Effect_SignedIn_DoesNotLoadAgain_WhenAlreadyLoaded()
    {
        _state.Value = Loaded(RightEnum.ManageUsers, false, RegistrationModeEnum.Open);

        await _effects.LoadOnSignIn(new(true, true, false, false, true), _dispatcher);

        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public async Task Effect_NotSignedIn_DoesNotLoad()
    {
        await _effects.LoadOnSignIn(new(false, false, false, false, true), _dispatcher);

        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public async Task Effect_Load_DropsItsAnswer_WhenTheUserSignedOutMeanwhile()
    {
        TaskCompletionSource gate = new();
        _admin.MyRightsGate = gate.Task;
        Task load = _effects.Load(new(), _dispatcher);

        await _effects.LoadOnSignIn(new(false, false, false, false, true), _dispatcher);
        gate.SetResult();
        await load;

        Assert.Empty(_dispatcher.Of<ActionRightsLoaded>());
    }

    [Fact]
    public void Reducer_ModeChanged_SetsOnlyTheMode()
    {
        FeatureRightsState state = Loaded(RightEnum.ManageUsers, true, RegistrationModeEnum.Closed);

        FeatureRightsState changed = FeatureRightsReducers.ReduceModeChanged(state, new(RegistrationModeEnum.InviteOnly));

        Assert.Equal(RegistrationModeEnum.InviteOnly, changed.Mode);
        Assert.Equal(state.Rights, changed.Rights);
        Assert.True(changed.IsLoaded);
    }

    [Fact]
    public async Task Effect_Load_OnFailure_DispatchesTheMessage()
    {
        _admin.Failure = new HttpRequestException("down");

        await _effects.Load(new(), _dispatcher);

        Assert.False(string.IsNullOrWhiteSpace(Assert.Single(_dispatcher.Of<ActionRightsFailed>()).Message));
    }

    [Fact]
    public async Task Effect_Load_OnFailure_AfterSignOut_SaysNothing()
    {
        TaskCompletionSource gate = new();
        _admin.MyRightsGate = gate.Task;
        _admin.Failure = new HttpRequestException("down");
        Task load = _effects.Load(new(), _dispatcher);

        await _effects.LoadOnSignIn(new(false, false, false, false, true), _dispatcher);
        gate.SetResult();
        await load;

        Assert.Empty(_dispatcher.ActionList);
    }

    [Fact]
    public void Reducer_Failed_KeepsTheRights_AndHoldsTheMessage()
    {
        FeatureRightsState state = Loaded(RightEnum.ManageUsers, false, RegistrationModeEnum.Open);

        FeatureRightsState failed = FeatureRightsReducers.ReduceFailed(state, new("The server could not be reached."));

        Assert.Equal(state.Rights, failed.Rights);
        Assert.True(failed.IsLoaded);
        Assert.Equal("The server could not be reached.", failed.LoadMessage);
    }

    [Fact]
    public void Reducer_Loaded_ClearsTheMessage()
    {
        FeatureRightsState failed = new() { LoadMessage = "Down." };

        Assert.Null(FeatureRightsReducers.ReduceLoaded(failed, new(RightSet.None, "a@example.com", null, RegistrationModeEnum.Open)).LoadMessage);
    }
}
