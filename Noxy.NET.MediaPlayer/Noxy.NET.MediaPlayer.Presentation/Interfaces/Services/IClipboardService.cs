namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// The clipboard of the platform.
public interface IClipboardService
{
    Task SetText(string text);
}
