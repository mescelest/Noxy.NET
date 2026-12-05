using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// Holds the media notification. While a song plays it is a foreground service, which is what keeps the app (and the sound) alive with the screen off.
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public class PlaybackService : Service
{
    // How long closing may take before the process ends anyway.
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(4);

    private static PlaybackService? _instance;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        _instance = this;

        // A button of the notification comes in as an action; the first start has none.
        string? action = intent?.Action;
        if (action is not null) MediaKeyService.Current?.Press(action);

        Show();

        return StartCommandResult.Sticky;
    }

    // The app was swiped away from the recent apps while the service ran: the sound stops and the session is left, then the process ends so that the next start is a clean one.
    public override void OnTaskRemoved(Intent? rootIntent)
    {
        base.OnTaskRemoved(rootIntent);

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
        if (_instance is { } running)
        {
            running.Show();
            return;
        }

        context.StartForegroundService(new Intent(context, typeof(PlaybackService)));
    }

    // Playback paused: the notification stays, and can be swiped away, and the service is no longer in the foreground.
    public static void Update(Context context)
    {
        PlaybackService? running = _instance;
        if (running is null) return;

        running.StopForeground(StopForegroundFlags.Detach);
        (context.GetSystemService(NotificationService) as NotificationManager)?.Notify(MediaKeyService.NotificationId, MediaKeyService.Current?.BuildNotification());
    }

    // Nothing is loaded any more.
    public static void Remove()
    {
        PlaybackService? running = _instance;
        if (running is null) return;

        running.StopForeground(StopForegroundFlags.Remove);
        running.StopSelf();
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
