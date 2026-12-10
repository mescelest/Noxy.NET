using Microsoft.Extensions.Logging;
using Noxy.NET.MusicTool.Interfaces;
using Noxy.NET.MusicTool.Services;
using Noxy.NET.MusicTool.WindowsApp.Services;
using Noxy.NET.Shared.UI.Interfaces;
using Noxy.NET.Shared.Windows;

namespace Noxy.NET.MusicTool.WindowsApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();

        string folderTools = Path.Combine(AppContext.BaseDirectory, AppConstants.FolderTools);
        builder.Services.AddSingleton<IToolRunner>(_ => new ProcessToolRunner(folderTools));
        builder.Services.AddSingleton(services => new DownloadService(services.GetRequiredService<IToolRunner>(), folderTools));
        builder.Services.AddSingleton(_ => new SettingsStore(Path.Combine(FileSystem.AppDataDirectory, AppConstants.FileSettings)));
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
