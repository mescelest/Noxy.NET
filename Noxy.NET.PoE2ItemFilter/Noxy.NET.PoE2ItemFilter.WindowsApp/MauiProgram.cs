using Fluxor;
using Microsoft.Extensions.Logging;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Persistence;
using Noxy.NET.PoE2ItemFilter.Presentation;
using Noxy.NET.PoE2ItemFilter.Presentation.Features.Libraries;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.PoE2ItemFilter.WindowsApp.Services;
using Noxy.NET.Shared.Interfaces;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.Windows;

namespace Noxy.NET.PoE2ItemFilter.WindowsApp;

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
            options.ScanAssemblies(typeof(LibraryState).Assembly);
        });
        builder.Services.AddPoE2ItemFilterPresentation();
        builder.Services.AddSingleton<IFilterStore>(services => new FilterStore(Path.Combine(FileSystem.AppDataDirectory, AppConstants.FolderRecovery), services.GetRequiredService<IBaseTypeCatalog>()));
        builder.Services.AddSingleton(services => new LibraryStore(Path.Combine(FileSystem.AppDataDirectory, AppConstants.FolderRecovery), services.GetRequiredService<IFilterStore>(), services.GetRequiredService<IBaseTypeCatalog>()));
        builder.Services.AddSingleton<IAccountStorage, SecureAccountStorage>();
        builder.Services.AddSingleton<IGoogleSignInService>(_ => new GoogleSignInService(new() { Timeout = TimeSpan.FromSeconds(AppConstants.ServerTimeoutSeconds) }));
        builder.Services.AddSingleton(services => new ServerAccountClient(new() { Timeout = TimeSpan.FromSeconds(AppConstants.ServerTimeoutSeconds) }, services.GetRequiredService<IAccountStorage>(), services.GetRequiredService<IGoogleSignInService>()));
        builder.Services.AddSingleton<IAccountSession>(services => services.GetRequiredService<ServerAccountClient>());
        builder.Services.AddSingleton<ILibraryRemote>(services => services.GetRequiredService<ServerAccountClient>());
        builder.Services.AddSingleton<IPublicationRemote>(services => services.GetRequiredService<ServerAccountClient>());
        builder.Services.AddSingleton<IPackageCodec, PackageCodec>();
        builder.Services.AddSingleton<LibraryItemCodec>();
        builder.Services.AddSingleton<LibraryMerger>();
        builder.Services.AddSingleton(_ => new LibraryBaseStore(Path.Combine(FileSystem.AppDataDirectory, AppConstants.FolderRecovery)));
        builder.Services.AddSingleton<LibraryStoreSwitch>();
        builder.Services.AddSingleton<ILibraryStore>(services => services.GetRequiredService<LibraryStoreSwitch>());
        builder.Services.AddSingleton<ILibrarySync>(services => services.GetRequiredService<LibraryStoreSwitch>());
        builder.Services.AddSingleton<IBaseTypeCatalog>(_ => new BaseTypeCatalog(Path.Combine(FileSystem.AppDataDirectory, AppConstants.FileGameData)));
        builder.Services.AddSingleton<ISettingsStore>(_ => new SettingsStore(Path.Combine(FileSystem.AppDataDirectory, AppConstants.FileSettings), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "My Games", "Path of Exile 2")));
        builder.Services.AddSingleton<IFileDialogs, FileDialogs>();
        builder.Services.AddSingleton<IPathPicker, PathPicker>();
        builder.Services.AddNoxyNETUICommonServices();
        builder.Services.AddNoxyNETCommonServices();
        builder.Services.AddSingleton<IWindowPlacementStorage, PreferenceWindowPlacementStorage>();
        builder.AddWindowStateKeeper(AppConstants.WindowMinimumWidth);

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
