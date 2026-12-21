using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.Steps;

namespace Noxy.NET.Deploy.Presentation.Services;

// The settings in force and the server sessions that go with them: one for the server of each application.
// Changing what a session connects with (address, user, key, host key) makes a new session for that application; anything else keeps it, so a run that saves what it found does not lose its connection.
public class DeployWorkspace(SettingsStore store, Func<ServerSettings, string, Func<string, Task>, IPrompts?, IRemoteSession> createSession, ILocalProcess local, string scratchFolder)
{
    private readonly Dictionary<string, IRemoteSession> _remoteMap = [];

    public event Action? Changed;

    // The repository folder is looked for from the app's folder until the user chooses one.
    public DeploySettings Settings { get; private set; } = WithRepoFolder(store.Load());

    // The session to the application's server, made when it is first asked for.
    public IRemoteSession RemoteFor(DeployApp app)
    {
        if (_remoteMap.TryGetValue(app.Key, out IRemoteSession? remote)) return remote;

        remote = createSession(Settings.ServerFor(app), Settings.ServerFor(app).KeyFile, fingerprint => SaveHostKey(app, fingerprint), null);
        _remoteMap[app.Key] = remote;
        return remote;
    }

    // The context of a run for one application; the MediaPlayer unless it is told otherwise.
    public DeployContext CreateContext(Action<LogLine> log, DeployApp? app = null)
    {
        DeployApp forApp = app ?? DeployApp.MediaPlayer;
        return new(RemoteFor(forApp), local, Settings, scratchFolder, log) { App = forApp };
    }

    // The status read unasked, over a session of its own that cannot open a dialog. Null when it cannot be had without asking.
    public async Task<TargetStatus?> ReadStatusQuietly(DeployApp app, IDeployTarget target, CancellationToken token)
    {
        QuietPrompts prompts = new();
        // The session connects only when something is run on it, so a target that cannot or need not use it costs nothing.
        Lazy<IRemoteSession> remote = new(() => createSession(Settings.ServerFor(app), Settings.ServerFor(app).KeyFile, fingerprint => SaveHostKey(app, fingerprint), prompts));
        DeployContext context = new(new LazyRemoteSession(remote), local, Settings, scratchFolder, _ => { }) { App = app };
        if (!target.CanReadStatusQuietly(context)) return null;

        try
        {
            return await target.ReadStatus(context, token);
        }
        catch (DeployStepException) when (prompts.WasAsked)
        {
            return null;
        }
        finally
        {
            if (remote.IsValueCreated) (remote.Value as IDisposable)?.Dispose();
        }
    }

    public void Save(DeploySettings settings)
    {
        List<DeployApp> changedList = DeployApp.All.Where(app => IsNewSession(Settings, settings, app)).ToList();
        store.Save(settings);
        Settings = settings;
        foreach (DeployApp app in changedList) DropSession(app);
        Changed?.Invoke();
    }

    // The session saves the host key the user trusted while it is connecting: it must go on with the same connection.
    public Task SaveHostKey(DeployApp app, string fingerprint)
    {
        DeploySettings settings = Settings.WithServer(app, Settings.ServerFor(app) with { HostKeySha256 = fingerprint });
        store.Save(settings);
        Settings = settings;
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    private static bool IsNewSession(DeploySettings before, DeploySettings after, DeployApp app)
    {
        ServerSettings was = before.ServerFor(app);
        ServerSettings now = after.ServerFor(app);
        return was.Address != now.Address || was.User != now.User || was.HostKeySha256 != now.HostKeySha256 || was.KeyFile != now.KeyFile;
    }

    private static DeploySettings WithRepoFolder(DeploySettings settings) =>
        settings.RepoFolder.Length > 0 ? settings : settings with { RepoFolder = RepoFinder.Find(AppContext.BaseDirectory) ?? "" };

    private void DropSession(DeployApp app)
    {
        if (!_remoteMap.Remove(app.Key, out IRemoteSession? remote)) return;

        (remote as IDisposable)?.Dispose();
    }
}
