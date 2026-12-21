using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Presentation.Services;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;
using Noxy.NET.Test.Shared.Deploy.Fakes;

namespace Noxy.NET.Test.Shared.Deploy;

public class DeployWorkspaceTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "noxydeploy-test-" + Guid.NewGuid().ToString("N"));
    private readonly List<(ServerSettings Server, string KeyFile, FakeRemoteSession Session)> _sessionList = [];
    private readonly DeployWorkspace _workspace;
    private readonly SettingsStore _store;
    private Func<IPrompts?, CancellationToken, Task>? _onRun;

    public DeployWorkspaceTest()
    {
        _store = new(Path.Combine(_folder, "settings.json"));
        _workspace = new(_store, (server, keyFile, _, prompts) =>
        {
            FakeRemoteSession session = new() { OnRun = _onRun is null ? null : (_, token) => _onRun(prompts, token) };
            _sessionList.Add((server, keyFile, session));
            return session;
        }, new FakeLocalProcess(), Path.Combine(_folder, "scratch"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private DeploySettings WithUser(DeployApp app, string user) => _workspace.Settings.WithServer(app, _workspace.Settings.ServerFor(app) with { User = user });

    private DeploySettings WithKeyFile(DeployApp app, string keyFile) => _workspace.Settings.WithServer(app, _workspace.Settings.ServerFor(app) with { KeyFile = keyFile });

    private DeploySettings WithAddress(DeployApp app, string address) => _workspace.Settings.WithServer(app, _workspace.Settings.ServerFor(app) with { Address = address });

    // A target that asks the server one thing, as the server's status does.
    private sealed class AskingTarget : IDeployTarget
    {
        public string Name => "Asking";
        public IReadOnlyList<DeployAction> Actions => [];
        public bool CanCheck { get; init; } = true;

        public bool CanReadStatusQuietly(DeployContext context) => CanCheck;

        public async Task<TargetStatus> ReadStatus(DeployContext context, CancellationToken token)
        {
            await context.TestRemote("true", token);
            return new("Fine", true);
        }
    }

    [Fact]
    public async Task ReadStatusQuietly_GivesTheStatus_OverItsOwnSession()
    {
        IRemoteSession shared = _workspace.RemoteFor(DeployApp.MediaPlayer);

        TargetStatus? status = await _workspace.ReadStatusQuietly(DeployApp.MediaPlayer, new AskingTarget(), CancellationToken.None);

        Assert.Equal("Fine", status?.Headline);
        Assert.Equal(2, _sessionList.Count);
        Assert.Same(shared, _workspace.RemoteFor(DeployApp.MediaPlayer));
    }

    [Fact]
    public async Task ReadStatusQuietly_WhenItWouldHaveToAsk_GivesNothing()
    {
        _onRun = async (prompts, token) =>
        {
            Assert.Null(await prompts!.AskPassword(PasswordReasonEnum.Login, token));
            throw new DeployStepException("No password was given.");
        };

        Assert.Null(await _workspace.ReadStatusQuietly(DeployApp.MediaPlayer, new AskingTarget(), CancellationToken.None));
    }

    [Fact]
    public async Task ReadStatusQuietly_AFailureThatIsNoQuestion_IsGivenToTheCaller()
    {
        _onRun = (_, _) => throw new DeployStepException("Could not connect.");

        await Assert.ThrowsAsync<DeployStepException>(() => _workspace.ReadStatusQuietly(DeployApp.MediaPlayer, new AskingTarget(), CancellationToken.None));
    }

    [Fact]
    public async Task ReadStatusQuietly_ATargetThatCannot_IsNotAsked()
    {
        Assert.Null(await _workspace.ReadStatusQuietly(DeployApp.MediaPlayer, new AskingTarget { CanCheck = false }, CancellationToken.None));
        Assert.Empty(_sessionList);
    }

    [Fact]
    public void RemoteFor_IsMadeOncePerApp_AndReused()
    {
        IRemoteSession media = _workspace.RemoteFor(DeployApp.MediaPlayer);
        IRemoteSession magpie = _workspace.RemoteFor(DeployApp.Magpie);

        Assert.Same(media, _workspace.RemoteFor(DeployApp.MediaPlayer));
        Assert.NotSame(media, magpie);
        Assert.Equal(2, _sessionList.Count);
    }

    [Fact]
    public void RemoteFor_ConnectsToThatAppsServer_WithItsKeyFile()
    {
        _workspace.Save(WithAddress(DeployApp.Magpie, "10.0.0.7"));
        _workspace.Save(WithKeyFile(DeployApp.Magpie, @"C:\k\work"));

        _workspace.RemoteFor(DeployApp.Magpie);

        Assert.Equal(("10.0.0.7", @"C:\k\work"), (_sessionList[0].Server.Address, _sessionList[0].KeyFile));
    }

    [Fact]
    public void Save_AnotherServerForOneApp_MakesANewSessionForThatAppOnly_AndPersists()
    {
        IRemoteSession media = _workspace.RemoteFor(DeployApp.MediaPlayer);
        IRemoteSession magpie = _workspace.RemoteFor(DeployApp.Magpie);

        _workspace.Save(WithAddress(DeployApp.Magpie, "10.0.0.9"));

        Assert.Same(media, _workspace.RemoteFor(DeployApp.MediaPlayer));
        Assert.NotSame(magpie, _workspace.RemoteFor(DeployApp.Magpie));
        Assert.Equal("10.0.0.9", _store.Load().ServerFor(DeployApp.Magpie).Address);
    }

    [Fact]
    public void Save_SomethingTheSessionDoesNotUse_KeepsTheSession()
    {
        IRemoteSession first = _workspace.RemoteFor(DeployApp.MediaPlayer);

        _workspace.Save(_workspace.Settings with { RepoFolder = @"D:\C# Projects\Noxy.NET" });
        _workspace.Save(_workspace.Settings.WithServer(DeployApp.MediaPlayer, _workspace.Settings.ServerFor(DeployApp.MediaPlayer) with { Domain = "music.example", Port = 6000 }));

        Assert.Same(first, _workspace.RemoteFor(DeployApp.MediaPlayer));
    }

    [Fact]
    public void Save_AnotherKeyFile_MakesANewSession()
    {
        IRemoteSession first = _workspace.RemoteFor(DeployApp.MediaPlayer);

        _workspace.Save(WithKeyFile(DeployApp.MediaPlayer, @"C:\k\other"));

        Assert.NotSame(first, _workspace.RemoteFor(DeployApp.MediaPlayer));
    }

    [Fact]
    public async Task SaveHostKey_KeepsTheSession_AndPersistsOnThatAppsServerOnly()
    {
        IRemoteSession first = _workspace.RemoteFor(DeployApp.Magpie);

        await _workspace.SaveHostKey(DeployApp.Magpie, "SHA256:abc");

        Assert.Same(first, _workspace.RemoteFor(DeployApp.Magpie));
        Assert.Equal("SHA256:abc", _store.Load().ServerFor(DeployApp.Magpie).HostKeySha256);
        Assert.Null(_store.Load().ServerFor(DeployApp.MediaPlayer).HostKeySha256);
    }

    [Fact]
    public void Save_ForgettingTheHostKey_MakesANewSession()
    {
        _workspace.SaveHostKey(DeployApp.MediaPlayer, "SHA256:abc").GetAwaiter().GetResult();
        IRemoteSession first = _workspace.RemoteFor(DeployApp.MediaPlayer);

        _workspace.Save(_workspace.Settings.WithServer(DeployApp.MediaPlayer, _workspace.Settings.ServerFor(DeployApp.MediaPlayer) with { HostKeySha256 = null }));

        Assert.NotSame(first, _workspace.RemoteFor(DeployApp.MediaPlayer));
    }

    [Fact]
    public void Save_RaisesChanged()
    {
        int raised = 0;
        _workspace.Changed += () => raised++;

        _workspace.Save(WithAddress(DeployApp.MediaPlayer, "10.0.0.9"));

        Assert.Equal(1, raised);
    }

    [Fact]
    public void CreateContext_UsesTheCurrentSettingsTheScratchFolderAndTheAppsSession()
    {
        _workspace.Save(WithAddress(DeployApp.MediaPlayer, "10.0.0.9"));

        DeployContext context = _workspace.CreateContext(_ => { });

        Assert.Equal("10.0.0.9", context.Server.Address);
        Assert.Equal(Path.Combine(_folder, "scratch"), context.Scratch);
        Assert.Same(_workspace.RemoteFor(DeployApp.MediaPlayer), context.Remote);
    }

    [Fact]
    public void CreateContext_ForAnApp_GivesThatAppsServer_AndNotTheOthers()
    {
        _workspace.Save(WithAddress(DeployApp.MediaPlayer, "10.0.0.9"));
        _workspace.Save(WithAddress(DeployApp.Magpie, "10.0.0.7"));

        DeployContext context = _workspace.CreateContext(_ => { }, DeployApp.Magpie);

        Assert.Equal(DeployApp.Magpie, context.App);
        Assert.Equal(("10.0.0.7", "magpie", 5001), (context.Server.Address, context.Server.Service, context.Server.Port));
        Assert.Same(_workspace.RemoteFor(DeployApp.Magpie), context.Remote);
        Assert.Equal(DeployApp.MediaPlayer, _workspace.CreateContext(_ => { }).App);
    }
}
