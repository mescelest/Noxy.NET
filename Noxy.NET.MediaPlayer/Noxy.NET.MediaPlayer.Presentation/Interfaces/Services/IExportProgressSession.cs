namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface IExportProgressSession : IDisposable
{
    // Cancelled when the user stops the export.
    CancellationToken Token { get; }

    // This many items are done.
    void Report(int done);
}
