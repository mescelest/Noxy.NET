using Fluxor;
using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Features.Shell;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.MediaPlayer.Presentation.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Features.TableColumns;

public class FeatureTableLayoutEffects(IDevicePreferenceStorage storageDevicePreference, ILogger<FeatureTableLayoutEffects> logger)
{
    [EffectMethod]
    public async Task Store(ActionTableLayoutChanged action, IDispatcher dispatcher)
    {
        try
        {
            await storageDevicePreference.Set(KeyOf(action.Table), TableLayoutSerializer.ToText(action.Layout));
        }
        catch (Exception exception)
        {
            // The choice just does not survive a restart; the type only, as the preferences belong to the platform.
            logger.LogWarning("The columns of a table could not be stored ({ExceptionType}).", exception.GetType().Name);
        }
    }

    [EffectMethod]
    public async Task Remove(ActionTableLayoutReset action, IDispatcher dispatcher)
    {
        try
        {
            await storageDevicePreference.Remove(KeyOf(action.Table));
        }
        catch (Exception exception)
        {
            logger.LogWarning("The columns of a table could not be removed ({ExceptionType}).", exception.GetType().Name);
        }
    }

    // A value that is missing or unreadable leaves the default layout.
    [EffectMethod]
    public async Task Restore(ActionShellStarted action, IDispatcher dispatcher)
    {
        foreach (TableKindEnum table in Enum.GetValues<TableKindEnum>())
        {
            try
            {
                TableLayout? layout = TableLayoutSerializer.TryParse(await storageDevicePreference.Get(KeyOf(table)));
                if (layout is not null) dispatcher.Dispatch(new ActionTableLayoutRestored(table, layout));
            }
            catch (Exception exception)
            {
                logger.LogWarning("The columns of a table could not be read ({ExceptionType}).", exception.GetType().Name);
            }
        }
    }

    public static string KeyOf(TableKindEnum table) => PresentationConstants.TableLayoutKeyPrefix + table;
}
