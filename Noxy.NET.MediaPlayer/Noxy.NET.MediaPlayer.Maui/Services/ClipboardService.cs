using System.Runtime.InteropServices;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Maui.Services;

public class ClipboardService : IClipboardService
{
    // Throws IOException when the platform will not take the text.
    public async Task SetText(string text)
    {
        try
        {
            await Clipboard.Default.SetTextAsync(text);
        }
        catch (Exception exception) when (exception is FeatureNotSupportedException or UnauthorizedAccessException or COMException)
        {
            throw new IOException("The clipboard could not be used.", exception);
        }
    }
}
