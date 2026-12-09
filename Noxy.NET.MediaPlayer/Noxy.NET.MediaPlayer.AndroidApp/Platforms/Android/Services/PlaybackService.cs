using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using OperationCanceledException = System.OperationCanceledException;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// Holds the media notification. While a song plays it is a foreground service, which is what keeps the app (and the sound) alive with the screen off.
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public class PlaybackService : Service
{
    // How long closing may take before the process ends anyway.
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(4);

    // How long the service stays in the foreground after a pause.
    private static readonly TimeSpan PausedGrace = TimeSpan.FromMinutes(3);

    private static PlaybackService? _instance;

    // The countdown after a pause, and whether a song played since the last time the service let go; under _releaseLock.
    private static readonly Lock _releaseLock = new();
    private static CancellationTokenSource? _release;
    private static bool _isHeld;

    // A song played in this process. Not so in a process that the system, or the user, started after the one that played was killed.
    private static bool _hasPlayed;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        _instance = this;

        // A button of the notification comes in as an action; the first start has none.
        string? action = intent?.Action;
        if (action is not null) MediaKeyService.Current?.Press(action);

        Show();

        // Not started again after the process was killed: what played went with it.
        return StartCommandResult.NotSticky;
    }

    // The app was swiped away from the recent apps while the service ran: the sound stops and the session is left, then the process ends so that the next start is a clean one.
    public override void OnTaskRemoved(Intent? rootIntent)
    {
        base.OnTaskRemoved(rootIntent);

        // Some phones kill the process at the swipe, and this call then reaches the next one, which has just been opened: it has nothing to close, and closing would remove the saved queue and end it.
        if (!_hasPlayed)
        {
            StopSelf();
            return;
        }

        _ = Task.Run(async () =>
        {
            AppCloser? closer = IPlatformApplication.Current?.Services.GetService<AppCloser>();
            if (closer is not null) await Task.WhenAny(closer.Close(), Task.Delay(CloseTimeout));

            StopForeground(StopForegroundFlags.Remove);
            StopSelf();
            Process.KillProcess(Process.MyPid());
        });
    }

    public override void OnDestroy()
    {
        if (ReferenceEquals(_instance, this)) _instance = null;

        base.OnDestroy();
    }

    // A song plays: the service starts, or the notification is brought up to date.
    public static void Start(Context context)
    {
        _hasPlayed = true;

        // A new pause gets its own grace time.
        CancelRelease();
        lock (_releaseLock) _isHeld = true;

        if (_instance is { } running)
        {
            running.Show();
            return;
        }

        context.StartForegroundService(new Intent(context, typeof(PlaybackService)));
    }

    // Playback paused: the service stays in the foreground for the grace time, so the system keeps the app and its notification alive and the song can be resumed from it. When the time is up the notification stays, and can be swiped away, and the service is no longer in the foreground.
    public static void Update(Context context)
    {
        PlaybackService? running = _instance;
        if (running is null) return;

        bool isHeld;
        lock (_releaseLock) isHeld = _isHeld;

        if (!isHeld)
        {
            Release(running, context);
            return;
        }

        running.Show();
        ScheduleRelease(context);
    }

    // Nothing is loaded any more.
    public static void Remove()
    {
        CancelRelease();

        PlaybackService? running = _instance;
        if (running is null) return;

        running.StopForeground(StopForegroundFlags.Remove);
        running.StopSelf();
    }

    private static void Release(PlaybackService running, Context context)
    {
        running.StopForeground(StopForegroundFlags.Detach);
        (context.GetSystemService(NotificationService) as NotificationManager)?.Notify(MediaKeyService.NotificationId, MediaKeyService.Current?.BuildNotification());
    }

    // One countdown per pause: a state change while paused (a seek, a new title) does not start it again.
    private static void ScheduleRelease(Context context)
    {
        CancellationTokenSource source;
        lock (_releaseLock)
        {
            if (_release is not null) return;

            source = new();
            _release = source;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(PausedGrace, source.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            lock (_releaseLock)
            {
                if (!ReferenceEquals(_release, source)) return;

                _release = null;
                _isHeld = false;
            }

            if (_instance is { } running) Release(running, context);
        });
    }

    // Playing again, or nothing loaded: the countdown ends and sends nothing.
    private static void CancelRelease()
    {
        CancellationTokenSource? source;
        lock (_releaseLock)
        {
            source = _release;
            _release = null;
            _isHeld = false;
        }

        source?.Cancel();
    }

    private void Show()
    {
        Notification? notification = MediaKeyService.Current?.BuildNotification();
        if (notification is null) return;

        // The type of the foreground service is told to the system from Android 10; before that the manifest has it.
        if (OperatingSystem.IsAndroidVersionAtLeast(29)) StartForeground(MediaKeyService.NotificationId, notification, ForegroundService.TypeMediaPlayback);
        else StartForeground(MediaKeyService.NotificationId, notification);
    }
}
