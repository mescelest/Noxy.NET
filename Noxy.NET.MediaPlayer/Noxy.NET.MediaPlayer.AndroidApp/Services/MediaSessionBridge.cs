using System.Diagnostics;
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
    IArtService serviceArt,
    PlaybackDisplayReader reader,
    IEnumerable<IMediaKeyService> serviceMediaKeyList) : IDisposable
{
    private readonly Lock _lock = new();
    private bool _started;
    private MediaKeyState? _last;
    private long _lastTime;

    // The picture of the album that is shown, kept until the album changes. It is fetched in the background, so the controls show the song first and the picture when it is there.
    private Guid? _artAlbumID;
    private byte[]? _art;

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
        serviceArt.Changed += OnArtChanged;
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
        MediaKeyState? toSend = null;
        Guid? albumToLoad = null;

        lock (_lock)
        {
            // A new album: the old picture goes at once, so it is never shown with another album's song.
            if (display.AlbumID != _artAlbumID)
            {
                _artAlbumID = display.AlbumID;
                _art = null;
                albumToLoad = display.AlbumID;
            }

            MediaKeyState state = new(display.IsPlaying, display.Title, display.Artist.ToNameText(), display.Position, display.Duration, display.AlbumID, _art);
            if (_last is null || _last.IsOutdatedBy(state, Stopwatch.GetElapsedTime(_lastTime)))
            {
                _last = state;
                _lastTime = Stopwatch.GetTimestamp();
                toSend = state;
            }
        }

        if (albumToLoad is { } albumID) _ = LoadArt(albumID);
        if (toSend is null) return;

        foreach (IMediaKeyService service in serviceMediaKeyList) service.SetState(toSend);
    }

    // The album's picture changed in the metadata sync.
    private void OnArtChanged()
    {
        Guid? albumID;
        lock (_lock) albumID = _artAlbumID;

        if (albumID is { } id) _ = LoadArt(id);
    }

    private async Task LoadArt(Guid albumID)
    {
        byte[]? art;
        try
        {
            art = await serviceArt.GetAlbumArt(albumID);
        }
        catch (Exception)
        {
            // No picture is no reason to stop the controls: the song shows without one.
            return;
        }

        lock (_lock)
        {
            // The song moved on while the picture came.
            if (_artAlbumID != albumID) return;

            _art = art;
        }

        Apply();
    }

    public void Dispose()
    {
        statePlayer.StateChanged -= OnChanged;
        stateLibrary.StateChanged -= OnChanged;
        serviceRemote.Changed -= Apply;
        serviceArt.Changed -= OnArtChanged;
    }
}
