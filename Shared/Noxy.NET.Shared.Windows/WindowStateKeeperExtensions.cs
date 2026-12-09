using Microsoft.Maui.LifecycleEvents;

namespace Noxy.NET.Shared.Windows;

public static class WindowStateKeeperExtensions
{
    // Makes the window of the app open where and as big as it was closed. The app registers an IWindowPlacementStorage as well: the keeper cannot be built without one. The minimum width is in device independent pixels.
    public static MauiAppBuilder AddWindowStateKeeper(this MauiAppBuilder builder, int minimumWidth)
    {
        builder.Services.AddSingleton(new WindowStateOptions(minimumWidth));
        builder.Services.AddSingleton<WindowStateKeeper>();
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows => windows.OnWindowCreated(window => IPlatformApplication.Current?.Services.GetRequiredService<WindowStateKeeper>().Attach(window))));

        return builder;
    }
}
