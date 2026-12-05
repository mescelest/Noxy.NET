using Noxy.NET.MediaPlayer.Maui.Services;
using Noxy.NET.MediaPlayer.Maui.Stores;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Maui.Extensions;

public static class ServiceCollectionExtension
{
    // The implementations of the Presentation contracts that work the same on Windows and Android.
    public static IServiceCollection AddMauiServices(this IServiceCollection services)
    {
        services.AddSingleton<ISessionStorage, SecureSessionStorage>();
        services.AddSingleton<IServerAddressStorage, PreferencesServerAddressStorage>();
        services.AddSingleton<IDevicePreferenceStorage, PreferencesDevicePreferenceStorage>();
        services.AddSingleton<IFileSaver, FileSaver>();
        services.AddSingleton<IPicturePicker, PicturePicker>();
        services.AddSingleton<IAudioPicker, AudioPicker>();
        services.AddSingleton<ILyricsPicker, LyricsPicker>();
        services.AddScoped<IExportProgress, ToastExportProgress>();
        services.AddSingleton<IFolderOpener, FolderOpener>();
        services.AddSingleton<IClipboardService, ClipboardService>();

        return services;
    }
}
