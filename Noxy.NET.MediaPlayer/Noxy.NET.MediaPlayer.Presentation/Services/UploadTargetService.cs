using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public sealed class UploadTargetService : IUploadTargetService
{
    private readonly Lock _lock = new();
    private Guid? _playlistID;

    public event Action? Changed;

    public Guid? PlaylistID
    {
        get
        {
            lock (_lock) return _playlistID;
        }
    }

    public void SetPlaylist(Guid playlistID)
    {
        lock (_lock)
        {
            if (_playlistID == playlistID) return;

            _playlistID = playlistID;
        }

        Changed?.Invoke();
    }

    public void ClearPlaylist(Guid playlistID)
    {
        lock (_lock)
        {
            if (_playlistID != playlistID) return;

            _playlistID = null;
        }

        Changed?.Invoke();
    }
}
