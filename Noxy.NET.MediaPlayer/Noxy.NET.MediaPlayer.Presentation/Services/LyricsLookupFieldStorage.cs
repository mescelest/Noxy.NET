using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

// Keeps which fields of the online lyrics lookup are searched by, on this device.
public class LyricsLookupFieldStorage(IDevicePreferenceStorage storageDevicePreference, ILogger<LyricsLookupFieldStorage> logger)
{
    public async Task<LyricsLookupFields> Load()
    {
        try
        {
            return LyricsLookupFields.Parse(await storageDevicePreference.Get(PresentationConstants.LyricsLookupFieldsKey));
        }
        catch (Exception exception)
        {
            // The type only, as the preferences belong to the platform.
            logger.LogWarning("The fields of the lyrics lookup could not be read ({ExceptionType}).", exception.GetType().Name);
            return LyricsLookupFields.Default;
        }
    }

    public async Task Save(LyricsLookupFields fields)
    {
        try
        {
            await storageDevicePreference.Set(PresentationConstants.LyricsLookupFieldsKey, fields.ToText());
        }
        catch (Exception exception)
        {
            logger.LogWarning("The fields of the lyrics lookup could not be stored ({ExceptionType}).", exception.GetType().Name);
        }
    }
}
