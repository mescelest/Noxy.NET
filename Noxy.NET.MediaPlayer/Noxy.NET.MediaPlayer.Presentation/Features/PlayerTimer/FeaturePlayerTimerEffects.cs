using Fluxor;
using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Presentation.Features.Shell;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Presentation.Features.PlayerTimer;

public class FeaturePlayerTimerEffects(IDevicePreferenceStorage storageDevicePreference, ILogger<FeaturePlayerTimerEffects> logger)
{
    private const string RemainingText = "true";
    private const string PlayedText = "false";

    [EffectMethod]
    public async Task Store(ActionPlayerTimerModeSet action, IDispatcher dispatcher)
    {
        try
        {
            await storageDevicePreference.Set(PresentationConstants.TimerShowRemainingKey, action.ShowRemaining ? RemainingText : PlayedText);
        }
        catch (Exception exception)
        {
            // The choice just does not survive a restart; the type only, as the preferences belong to the platform.
            logger.LogWarning("The timer choice could not be stored ({ExceptionType}).", exception.GetType().Name);
        }
    }

    // A value that is missing, unreadable or not one of the two means the time played.
    [EffectMethod]
    public async Task Restore(ActionShellStarted action, IDispatcher dispatcher)
    {
        bool showRemaining = false;
        try
        {
            showRemaining = await storageDevicePreference.Get(PresentationConstants.TimerShowRemainingKey) == RemainingText;
        }
        catch (Exception exception)
        {
            logger.LogWarning("The timer choice could not be read ({ExceptionType}).", exception.GetType().Name);
        }

        dispatcher.Dispatch(new ActionPlayerTimerModeRestored(showRemaining));
    }
}
