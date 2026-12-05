using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// What happens when the user swipes the app away: the phone pauses, tells the server its final state and leaves the live session, so another device can take over at once and not after the server has waited for a device that is gone.
public class AppCloser(IPlayerService servicePlayer, IPlaybackReporterService serviceReporter, IMediaHubService serviceMediaHub, ILogger<AppCloser> logger)
{
    // Each step is tried whatever the one before did: leaving the session matters most and must not depend on the others.
    public async Task Close()
    {
        await Attempt(servicePlayer.Pause);
        await Attempt(serviceReporter.ReportNow);
        await Attempt(serviceReporter.SaveNow);
        await Attempt(serviceMediaHub.Stop);
    }

    // What failed is named by its type only: a message could hold a queue or a token.
    private async Task Attempt(Func<Task> step)
    {
        try
        {
            await step();
        }
        catch (Exception exception)
        {
            logger.LogWarning("A step of closing the app failed: {ExceptionType}", exception.GetType().Name);
        }
    }
}
