using Fluxor;
using Microsoft.AspNetCore.Components.WebView.Maui;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using Microsoft.UI.Xaml;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Maui.Extensions;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.MediaPlayer.WindowsApp.Resources;
using Noxy.NET.MediaPlayer.WindowsApp.Services;
using Noxy.NET.Shared.Interfaces;
using Noxy.NET.Shared.Windows;

// ReSharper disable once RedundantUsingDirective

namespace Noxy.NET.MediaPlayer.WindowsApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"); });

        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddFluxor(options =>
        {
            options.ScanAssemblies(typeof(MauiProgram).Assembly);
            options.ScanAssemblies(typeof(PresentationAssemblyMarker).Assembly);
        });
        builder.Services.AddSingleton(new ClientIdentity(AppTexts.AppName, ServerIdentity.Name));
        builder.Services.AddPresentation();
        builder.Services.AddStorage(FileSystem.AppDataDirectory);
        builder.Services.AddMauiServices();
        builder.Services.AddNoxyNETUICommonServices();
        builder.Services.AddNoxyNETCommonServices();
        builder.Services.AddSingleton<IGoogleSignInService>(_ => new GoogleSignInService(new()));
        builder.Services.AddSingleton<AudioOutputStore>();
        builder.Services.AddSingleton<IAudioPlayer, AudioPlayer>();
        builder.Services.AddSingleton<MediaKeyService>();
        // Scoped, like the theme service: the script runtime belongs to the web view.
        builder.Services.AddScoped<IBlobUriStore, JsBlobUriStore>();
        builder.Services.AddScoped<IArtBlobService, ArtBlobService>();
        builder.Services.AddSingleton<AppVisibility>();
        builder.Services.AddSingleton<WindowVisibilityWatcher>();
        builder.Services.AddSingleton<IWindowPlacementStorage, DevicePreferenceWindowPlacementStorage>();
        builder.Services.AddSingleton<IMediaKeyService>(services => services.GetRequiredService<MediaKeyService>());
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows => windows.OnWindowCreated(window =>
        {
            IPlatformApplication.Current?.Services.GetRequiredService<MediaKeyService>().Attach(window);
            IPlatformApplication.Current?.Services.GetRequiredService<WindowVisibilityWatcher>().Attach(window);
        })));
        builder.AddWindowStateKeeper(PresentationConstants.WindowMinimumWidth);

        // Windows refuses a file dragged in from outside the window (the "can't drop here" cursor) unless the WinUI web view allows drops; MAUI before 10.0.120 leaves it off.
        BlazorWebViewHandler.BlazorWebViewMapper.AppendToMapping(nameof(UIElement.AllowDrop), (handler, _) => handler.PlatformView.AllowDrop = true);

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        MauiApp app = builder.Build();

        // Not awaited: it never throws, and the app must show its first screen without waiting for the network.
        _ = app.Services.GetRequiredService<IAppStartupService>().Start();

        // Created now so that it listens to the media keys from the first moment.
        _ = app.Services.GetRequiredService<IHotkeyService>();

        return app;
    }
}
