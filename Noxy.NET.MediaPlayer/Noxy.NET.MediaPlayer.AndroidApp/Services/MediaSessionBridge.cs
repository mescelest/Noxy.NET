using Fluxor;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Features.Player;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// Tells the system controls (lock screen, headset, notification) what the player shows. It listens to the state and not to a component, so it goes on while the screen is off and nothing is drawn.
public class MediaSessionBridge(
    IState<FeaturePlayerState> statePlayer,
    IState<FeatureLibraryState> stateLibrary,
    IRemotePlaybackService serviceRemote,
    PlaybackDisplayReader reader,
    IEnumerable<IMediaKeyService> serviceMediaKeyList) : IDisposable
{
    private readonly Lock _lock = new();
    private bool _started;
    private MediaKeyState? _last;

    public void Start()
    {
        lock (_lock)
        {
            if (_started) return;

            _started = true;
        }

        statePlayer.StateChanged += OnChanged;
        stateLibrary.StateChanged += OnChanged;
        serviceRemote.Changed += Apply;
        Apply();
    }

    private void OnChanged(object? sender, EventArgs args)
    {
        Apply();
    }

    // The overlay is told only when what it shows changed, not on every tick of the position.
    private void Apply()
    {
        PlaybackDisplay display = reader.Read();
        MediaKeyState state = new(display.IsPlaying, display.Title, display.Artist.ToNameText());

        lock (_lock)
        {
            if (state == _last) return;

            _last = state;
        }

        foreach (IMediaKeyService service in serviceMediaKeyList) service.SetState(state);
    }

    public void Dispose()
    {
        statePlayer.StateChanged -= OnChanged;
        stateLibrary.StateChanged -= OnChanged;
        serviceRemote.Changed -= Apply;
    }
}
