using Fluxor;
using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.AndroidApp.Resources;
using Noxy.NET.MediaPlayer.AndroidApp.Services;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Maui.Extensions;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Noxy.NET.Shared.Interfaces;

namespace Noxy.NET.MediaPlayer.AndroidApp;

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
        // Android reports "localhost" as the machine name: the name the user gave the phone is the better start of its default name, and a phone with none (or that "localhost" too) is "AndroidPhone".
        builder.Services.AddSingleton<Func<string>>(() => DeviceInfo.Name is { Length: > 0 } name && !name.Equals("localhost", StringComparison.OrdinalIgnoreCase) ? name : "AndroidPhone");
        builder.Services.AddSingleton(new ClientIdentity(AndroidTexts.AppName, ServerIdentity.Name));
        builder.Services.AddPresentation();
        builder.Services.AddStorage(FileSystem.AppDataDirectory);
        builder.Services.AddMauiServices();
        builder.Services.AddNoxyNETUICommonServices();
        builder.Services.AddNoxyNETCommonServices();
        builder.Services.AddSingleton<IGoogleSignInService, GoogleSignInService>();
        builder.Services.AddSingleton<IAudioPlayer, AudioPlayer>();
        builder.Services.AddSingleton<AudioOutput>();
        builder.Services.AddSingleton<AppVisibility>();
        // Scoped, like the theme service: the script runtime belongs to the web view.
        builder.Services.AddScoped<IBlobUriStore, JsBlobUriStore>();
        builder.Services.AddScoped<IArtBlobService, ArtBlobService>();
        builder.Services.AddScoped<MediaSessionBridge>();
        builder.Services.AddSingleton<AppCloser>();
        builder.Services.AddScoped<PlaybackDisplayReader>();
        builder.Services.AddScoped<SearchMemory>();
        builder.Services.AddScoped<SelectedRows>();
        builder.Services.AddScoped<RoleListNotifier>();
        builder.Services.AddScoped<InviteListNotifier>();
        builder.Services.AddScoped<SongEditSession>();
        builder.Services.AddSingleton<MediaKeyService>();
        builder.Services.AddSingleton<IMediaKeyService>(services => services.GetRequiredService<MediaKeyService>());

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        MauiApp app = builder.Build();


        // Not awaited: it never throws, and the app must show its first screen without waiting for the network.
        _ = app.Services.GetRequiredService<IAppStartupService>().Start();

        // Created now so that it listens to the media buttons from the first moment.
        _ = app.Services.GetRequiredService<IHotkeyService>();

        return app;
    }
}
