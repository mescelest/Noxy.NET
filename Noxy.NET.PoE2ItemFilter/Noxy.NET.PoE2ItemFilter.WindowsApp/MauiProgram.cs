using Fluxor;
using Microsoft.Extensions.Logging;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Persistence;
using Noxy.NET.PoE2ItemFilter.Presentation;
using Noxy.NET.PoE2ItemFilter.Presentation.Features;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.PoE2ItemFilter.WindowsApp.Services;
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
            options.ScanAssemblies(typeof(FilterFeatureState).Assembly);
        });
        builder.Services.AddPoE2ItemFilterPresentation();
        builder.Services.AddSingleton<IFilterStore>(_ => new FilterStore(Path.Combine(FileSystem.AppDataDirectory, AppConstants.FolderRecovery)));
        builder.Services.AddSingleton<IBaseTypeCatalog, BaseTypeCatalog>();
        builder.Services.AddSingleton<IFileDialogs, FileDialogs>();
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
