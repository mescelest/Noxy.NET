using Microsoft.Extensions.Logging;
using Noxy.NET.Accounts.Presentation.Services;
using Noxy.NET.Accounts.WindowsApp.Services;
using Noxy.NET.Shared.Client;
using Noxy.NET.Shared.Interfaces;
using Noxy.NET.Shared.Windows;

namespace Noxy.NET.Accounts.WindowsApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();

        HttpClient client = new() { Timeout = TimeSpan.FromSeconds(AppConstants.ServerTimeoutSeconds) };
        builder.Services.AddSingleton(client);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IKeyValueStore, PreferencesStore>();
        builder.Services.AddSingleton<ISecretStore, SecureStore>();
        builder.Services.AddSingleton<IGoogleSignInService>(_ => new GoogleSignInService(new() { Timeout = TimeSpan.FromSeconds(AppConstants.ServerTimeoutSeconds) }));
        builder.Services.AddSingleton<ServerResolver>();
        builder.Services.AddSingleton<TabSessionFactory>();
        builder.Services.AddSingleton<TabService>();
        builder.Services.AddNoxyNETUICommonServices();
        builder.Services.AddNoxyNETCommonServices();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
