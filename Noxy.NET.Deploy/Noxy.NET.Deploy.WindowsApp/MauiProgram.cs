using Fluxor;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Presentation.Features.Run;
using Noxy.NET.Deploy.Presentation.Services;
using Noxy.NET.Deploy.Services;
using Noxy.NET.Deploy.WindowsApp.Services;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.Windows;

namespace Noxy.NET.Deploy.WindowsApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddFluxor(options =>
        {
            options.ScanAssemblies(typeof(MauiProgram).Assembly);
            options.ScanAssemblies(typeof(RunState).Assembly);
            // One store for the whole app: the singleton services (prompts, runs) dispatch to the one the window shows.
            options.WithLifetime(StoreLifetime.Singleton);
        });

        string settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppConstants.FolderSettings, AppConstants.FileSettings);
        builder.Services.AddSingleton(_ => new SettingsStore(settingsPath));
        builder.Services.AddSingleton<SecretMasker>();
        builder.Services.AddSingleton<PromptService>();
        builder.Services.AddSingleton<IPrompts>(services => services.GetRequiredService<PromptService>());
        builder.Services.AddSingleton<RunService>();
        builder.Services.AddSingleton<ILocalProcess, LocalProcess>();
        builder.Services.AddSingleton<SudoPasswordSession>();
        builder.Services.AddSingleton(services => new DeployWorkspace(
            services.GetRequiredService<SettingsStore>(),
            (server, keyFile, saveHostKey, prompts) => new SshRemoteSession(server, keyFile, server.HostKeySha256, saveHostKey, services.GetRequiredService<SudoPasswordSession>(), prompts ?? services.GetRequiredService<IPrompts>(),
                services.GetRequiredService<SecretMasker>()),
            services.GetRequiredService<ILocalProcess>(),
            Path.Combine(Path.GetTempPath(), AppConstants.FolderSettings)));
        builder.Services.AddSingleton<IPathPicker, PathPicker>();

        builder.Services.AddNoxyNETUICommonServices();
        builder.Services.AddNoxyNETCommonServices();
        builder.Services.AddSingleton<IWindowPlacementStorage, PreferenceWindowPlacementStorage>();
        builder.AddWindowStateKeeper(AppConstants.WindowMinimumWidth);

#if WINDOWS
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows => windows.OnWindowCreated(CloseGuard.Attach)));
#endif

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
