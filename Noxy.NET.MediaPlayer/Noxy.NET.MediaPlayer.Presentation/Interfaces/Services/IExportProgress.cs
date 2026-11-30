namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// Shows how far an export of several items has come, and lets the user stop it. The App shows it as a toast; the service does not know how it is shown.
public interface IExportProgress
{
    // Starts showing an export of this many items; the session is disposed when the export is over, however it ends.
    IExportProgressSession Begin(int total);
}
