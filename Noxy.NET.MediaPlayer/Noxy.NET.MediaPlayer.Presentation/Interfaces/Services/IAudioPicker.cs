using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Lets the user choose audio files from the device, with the dialog of the platform and not the one of the web view. The dialog only offers the kinds of file the server takes.
public interface IAudioPicker
{
    // The files in the order the dialog gave them, ready to be uploaded; empty when the user cancelled the dialog, which is not an error. Each file is read from where it is when it is sent.
    Task<List<UploadFile>> Pick();
}
