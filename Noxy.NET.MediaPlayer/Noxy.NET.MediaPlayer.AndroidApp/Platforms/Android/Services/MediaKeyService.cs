using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Media;
using Android.Media.Session;
using Noxy.NET.MediaPlayer.AndroidApp.Resources;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The media session of the app: the lock screen, the headset buttons and the media notification read what is set here, and send their buttons back as the events. The notification lives in PlaybackService, which keeps playback going with the screen off.
public class MediaKeyService : IMediaKeyService
{
    // The longest side of the picture the system gets: more is only memory, as the controls show it small.
    private const int ArtSize = 512;

    public const string ChannelId = "playback";
    public const int NotificationId = 1;
    public const string ActionPlayPause = "com.noxy.net.mediaplayer.PLAY_PAUSE";
    public const string ActionNext = "com.noxy.net.mediaplayer.NEXT";
    public const string ActionPrevious = "com.noxy.net.mediaplayer.PREVIOUS";

    private readonly Context _context = Android.App.Application.Context;
    private readonly Lock _lock = new();
    private MediaSession? _session;
    private MediaKeyState _state = new(false, string.Empty, string.Empty);
    private bool _isNotificationAsked;

    // The picture decoded once for each array it came in, so a change of position does not decode it again.
    private byte[]? _artBytes;
    private Bitmap? _artBitmap;

    public MediaKeyService()
    {
        Current = this;
    }

    // The service asks for the notification it shows.
    public static MediaKeyService? Current { get; private set; }

    public event Action? PlayPausePressed;

    public event Action? NextPressed;

    public event Action? PreviousPressed;

    public event Action? StopPressed;

    public event Action<TimeSpan>? SeekRequested;

    public void SetState(MediaKeyState state)
    {
        lock (_lock) _state = state;

        EnsureSession();
        ApplySession(state);

        if (string.IsNullOrEmpty(state.Title))
        {
            PlaybackService.Remove();
            return;
        }

        if (state.IsPlaying)
        {
            AskForNotificationPermission();
            PlaybackService.Start(_context);
        }
        else
        {
            PlaybackService.Update(_context);
        }
    }

    // What the service shows: the song, and the buttons of the session.
    public Notification BuildNotification()
    {
        MediaKeyState state;
        lock (_lock) state = _state;

        EnsureChannel();
        EnsureSession();

        Notification.MediaStyle style = new Notification.MediaStyle()!.SetMediaSession(_session!.SessionToken)!.SetShowActionsInCompactView(0, 1, 2)!;
        Intent open = new Intent(_context, typeof(MainActivity)).SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop)!;

        Notification.Builder builder = new Notification.Builder(_context, ChannelId)!
            .SetSmallIcon(Android.Resource.Drawable.IcMediaPlay)!
            .SetContentTitle(state.Title)!
            .SetContentText(state.Artist)!
            .SetContentIntent(PendingIntent.GetActivity(_context, 0, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent))!
            .SetVisibility(NotificationVisibility.Public)!
            .SetOnlyAlertOnce(true)!
            .SetOngoing(state.IsPlaying)!
            .SetStyle(style)!;

        if (ArtBitmap(state.Art) is { } art) builder.SetLargeIcon(art);

        builder.AddAction(Action(Android.Resource.Drawable.IcMediaPrevious, AndroidTexts.PlaybackPrevious, ActionPrevious));
        builder.AddAction(state.IsPlaying
            ? Action(Android.Resource.Drawable.IcMediaPause, AndroidTexts.PlaybackPause, ActionPlayPause)
            : Action(Android.Resource.Drawable.IcMediaPlay, AndroidTexts.PlaybackPlay, ActionPlayPause));
        builder.AddAction(Action(Android.Resource.Drawable.IcMediaNext, AndroidTexts.PlaybackNext, ActionNext));

        return builder.Build()!;
    }

    // A button of the notification, sent by the service.
    public void Press(string? action)
    {
        switch (action)
        {
            case ActionPlayPause:
                PlayPausePressed?.Invoke();
                break;
            case ActionNext:
                NextPressed?.Invoke();
                break;
            case ActionPrevious:
                PreviousPressed?.Invoke();
                break;
        }
    }

    private Notification.Action Action(int icon, string title, string action)
    {
        Intent intent = new Intent(_context, typeof(PlaybackService)).SetAction(action)!;
        PendingIntent pending = PendingIntent.GetService(_context, 0, intent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent)!;

        return new Notification.Action.Builder(Icon.CreateWithResource(_context, icon), title, pending).Build()!;
    }

    private void EnsureChannel()
    {
        NotificationManager? manager = _context.GetSystemService(Context.NotificationService) as NotificationManager;
        if (manager?.GetNotificationChannel(ChannelId) is not null) return;

        NotificationChannel channel = new(ChannelId, AndroidTexts.PlaybackChannelName, NotificationImportance.Low);
        manager?.CreateNotificationChannel(channel);
    }

    private void EnsureSession()
    {
        lock (_lock)
        {
            if (_session is not null) return;

            _session = new(_context, "NoxyPlayer");
            _session.SetCallback(new SessionCallback(this));
            _session.Active = true;
        }
    }

    private void ApplySession(MediaKeyState state)
    {
        MediaSession? session;
        lock (_lock) session = _session;
        if (session is null) return;

        PlaybackStateCode code = state.IsPlaying ? PlaybackStateCode.Playing : PlaybackStateCode.Paused;
        PlaybackState.Builder playback = new PlaybackState.Builder()!
            .SetActions(PlaybackState.ActionPlay | PlaybackState.ActionPause | PlaybackState.ActionPlayPause | PlaybackState.ActionSkipToNext | PlaybackState.ActionSkipToPrevious | PlaybackState.ActionStop | PlaybackState.ActionSeekTo)!
            // The speed is what the system counts the position on with: none while paused.
            .SetState(code, (long)state.Position.TotalMilliseconds, state.IsPlaying ? 1f : 0f)!;
        session.SetPlaybackState(playback.Build());

        MediaMetadata.Builder metadata = new MediaMetadata.Builder()!
            .PutString(MediaMetadata.MetadataKeyTitle, state.Title)!
            .PutString(MediaMetadata.MetadataKeyArtist, state.Artist)!
            .PutLong(MediaMetadata.MetadataKeyDuration, (long)state.Duration.TotalMilliseconds)!;

        // The lock screen, and the notification from Android 13, take the picture from here; older notifications from their large icon.
        if (ArtBitmap(state.Art) is { } art) metadata.PutBitmap(MediaMetadata.MetadataKeyAlbumArt, art);

        session.SetMetadata(metadata.Build());
    }

    // The picture as the system wants it, or null when there is none or it cannot be read: the song then shows without one.
    private Bitmap? ArtBitmap(byte[]? art)
    {
        if (art is null) return null;

        lock (_lock)
        {
            if (ReferenceEquals(art, _artBytes)) return _artBitmap;
        }

        Bitmap? decoded = BitmapFactory.DecodeByteArray(art, 0, art.Length);
        Bitmap? bitmap = decoded;
        if (decoded is not null && Math.Max(decoded.Width, decoded.Height) > ArtSize)
        {
            float scale = (float)ArtSize / Math.Max(decoded.Width, decoded.Height);
            bitmap = Bitmap.CreateScaledBitmap(decoded, Math.Max(1, (int)(decoded.Width * scale)), Math.Max(1, (int)(decoded.Height * scale)), true);
        }

        lock (_lock)
        {
            _artBytes = art;
            _artBitmap = bitmap;
        }

        return bitmap;
    }

    // Android 13 and later show the notification only when the user allowed it. The service runs without it, so playback does not wait for the answer.
    private void AskForNotificationPermission()
    {
        if (_isNotificationAsked) return;

        _isNotificationAsked = true;
        _ = MainThread.InvokeOnMainThreadAsync(() => Permissions.RequestAsync<Permissions.PostNotifications>());
    }

    // The buttons of the lock screen, the headset and the system media controls. Each one is passed on only when it changes something, so a repeated Play does not pause.
    private sealed class SessionCallback(MediaKeyService owner) : MediaSession.Callback
    {
        public override void OnPlay()
        {
            if (!IsPlaying) owner.PlayPausePressed?.Invoke();
        }

        public override void OnPause()
        {
            if (IsPlaying) owner.PlayPausePressed?.Invoke();
        }

        public override void OnSkipToNext() => owner.NextPressed?.Invoke();

        public override void OnSkipToPrevious() => owner.PreviousPressed?.Invoke();

        public override void OnStop() => owner.StopPressed?.Invoke();

        public override void OnSeekTo(long pos) => owner.SeekRequested?.Invoke(TimeSpan.FromMilliseconds(pos));

        private bool IsPlaying
        {
            get
            {
                lock (owner._lock) return owner._state.IsPlaying;
            }
        }
    }
}
