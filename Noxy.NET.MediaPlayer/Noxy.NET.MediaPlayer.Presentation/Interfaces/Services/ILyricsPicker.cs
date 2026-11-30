namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Lets the user choose lyrics files (.lrc and .txt) from the device, with the dialog of the platform.
public interface ILyricsPicker
{
    // The chosen files with what is in them; empty when the user cancelled the dialog, which is not an error. A lyrics file is small, so it is read whole.
    Task<List<(string FileName, byte[] Content)>> Pick();
}
