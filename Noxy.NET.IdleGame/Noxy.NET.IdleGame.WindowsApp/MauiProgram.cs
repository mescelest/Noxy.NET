using Fluxor;
using Microsoft.Extensions.Logging;
using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Presentation.Features.Game;
using Noxy.NET.IdleGame.Storage;
using Noxy.NET.IdleGame.WindowsApp.Services;
using Noxy.NET.Shared.Client;
using Noxy.NET.Shared.Interfaces;
using Noxy.NET.Shared.Windows;

namespace Noxy.NET.IdleGame.WindowsApp;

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
            options.ScanAssemblies(typeof(GameState).Assembly);
        });
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(new ClientIdentity(AppConstants.AppName, AppConstants.ServerName));
        builder.Services.AddSingleton(new ClientKeys(AppConstants.ServerAddressKey, AppConstants.ServerAddressListKey, AppConstants.RefreshTokenKey, AppConstants.SignInMethodKey));
        builder.Services.AddSingleton<IKeyValueStore, PreferencesStore>();
        builder.Services.AddSingleton<ISecretStore, SecureStore>();
        builder.Services.AddSingleton<IGoogleSignInService>(_ => new GoogleSignInService(new() { Timeout = TimeSpan.FromSeconds(AppConstants.ServerTimeoutSeconds) }));
        builder.Services.AddSharedClient();
        builder.Services.AddSingleton<IGameServer>(services =>
            new GameServerClient(new() { Timeout = TimeSpan.FromSeconds(AppConstants.ServerTimeoutSeconds) }, services.GetRequiredService<ISessionService>(), services.GetRequiredService<IServerAddressStorage>()));
        builder.Services.AddNoxyNETUICommonServices();
        builder.Services.AddNoxyNETCommonServices();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
