using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Services;

namespace Noxy.NET.MediaPlayer.AndroidApp;

public partial class App
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        MainPage page = new();
        Window window = new(page);

        // Screen off counts as stopped too.
        window.Stopped += (_, _) => page.PauseDrawing();
        window.Resumed += (_, _) => page.ResumeDrawing();

        AppVisibility? visibility = activationState?.Context.Services.GetService<AppVisibility>();
        if (visibility is not null)
        {
            window.Stopped += (_, _) => visibility.Hide();
            window.Resumed += (_, _) => visibility.Show();
        }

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
