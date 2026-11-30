using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

// Shows nothing and cannot be stopped: for a host that has no place to show progress.
public sealed class NoExportProgress : IExportProgress
{
    public IExportProgressSession Begin(int total)
    {
        return new Session();
    }

    private sealed class Session : IExportProgressSession
    {
        public CancellationToken Token => CancellationToken.None;

        public void Report(int done) { }

        public void Dispose() { }
    }
}
