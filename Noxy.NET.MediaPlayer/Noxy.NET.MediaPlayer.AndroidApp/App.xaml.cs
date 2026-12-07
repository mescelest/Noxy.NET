using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.AndroidApp;

public partial class App
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Window window = new(new MainPage());

        // The queue is kept in memory while the app runs and written when it leaves the foreground: Android may end a background app without a word.
        IPlaybackReporterService? reporter = activationState?.Context.Services.GetService<IPlaybackReporterService>();
        if (reporter is not null)
        {
            window.Stopped += (_, _) => _ = Task.Run(reporter.SaveNow);
        }

        // Android drops the connection of an app in the background and it stops trying after a while, so coming back connects and reads the lists again.
        IMediaHubService? hub = activationState?.Context.Services.GetService<IMediaHubService>();
        if (hub is not null)
        {
            window.Resumed += (_, _) => _ = Task.Run(hub.Refresh);
        }

        return window;
    }
}
