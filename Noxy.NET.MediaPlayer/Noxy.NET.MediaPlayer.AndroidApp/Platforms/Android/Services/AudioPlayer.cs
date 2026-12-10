using Android.Content;
using Android.Media;
using Android.OS;
using Java.Lang;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;
using AndroidMediaPlayer = Android.Media.MediaPlayer;
using Exception = System.Exception;
using Math = System.Math;
using Object = Java.Lang.Object;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// Two platform players, the loaded file and the one opened ahead of it, as the Windows player does: the crossfade is this class running the two volumes on the curve, so gapless and crossfade behave the same on both platforms.
public class AudioPlayer : Object, IAudioPlayer, AudioManager.IOnAudioFocusChangeListener
{
    private const int ChangedIntervalMilliseconds = 1000;
    private const int FadeIntervalMilliseconds = 50;
    private const string DecodeFailure = "The file could not be played.";

    private readonly Lock _lock = new();
    private readonly Timer _timer;
    private readonly Timer _fadeTimer;
    private readonly AudioManager? _audioManager = Android.App.Application.Context.GetSystemService(Context.AudioService) as AudioManager;
    private readonly AudioAttributes _attributes = new AudioAttributes.Builder()!.SetContentType(AudioContentType.Music)!.SetUsage(AudioUsageKind.Media)!.Build()!;
    private AudioFocusRequestClass? _focusRequest;

    // The file that plays and the one opened ahead of it, paused. Under _lock when they are replaced.
    private Slot? _current;
    private Slot? _next;
    private double _volume = 1;
    private TimeSpan _crossfade;

    // Both files play and their volumes are on the curve. Under _lock.
    private bool _fading;

    // Counts every time the preloaded file is dropped or the loaded one replaced, so a file that was still opening when that happened is not kept afterwards. Under _lock.
    private int _generation;

    // A fade step and the letting go of a player never overlap. A step that already holds a player cannot touch it after it was released.
    private readonly Lock _fadeLock = new();

    // Playback that another app took the audio focus from for a moment: it goes on when the focus comes back.
    private bool _resumeOnFocus;

    public AudioPlayer()
    {
        _timer = new(_ => Changed?.Invoke(), null, Timeout.Infinite, Timeout.Infinite);
        _fadeTimer = new(_ => FadeStep(), null, Timeout.Infinite, Timeout.Infinite);

        // Sent when the sound is about to move to the speaker: headphones pulled out or disconnected. The player lives as long as the app, so the receiver is never taken off.
        IntentFilter noisy = new(AudioManager.ActionAudioBecomingNoisy);
        if (OperatingSystem.IsAndroidVersionAtLeast(33)) Android.App.Application.Context.RegisterReceiver(new NoisyReceiver(this), noisy, ReceiverFlags.NotExported);
        else Android.App.Application.Context.RegisterReceiver(new NoisyReceiver(this), noisy);
    }

    // A pause like one the user asked for: unlike a short loss of the audio focus, nothing resumes by itself afterwards.
    private void PauseForNoise()
    {
        _ = Pause();
        OutputLost?.Invoke();
    }

    public event Action? Changed;

    public event Action? Ended;

    public event Action? Advanced;

    public event Action<string>? Failed;

    public event Action? OutputLost;

    public TimeSpan Position => _current?.Position ?? TimeSpan.Zero;

    public TimeSpan Duration => _current?.Duration ?? TimeSpan.Zero;

    public bool IsPlaying => _current?.IsPlaying ?? false;

    public async Task Load(string path)
    {
        await Stop();

        try
        {
            Slot slot = await Open(path, _volume);

            // The player is the current one before its events are listened to, or an early event would look stale.
            lock (_lock) _current = slot;

            Listen(slot);
            Changed?.Invoke();
        }
        catch (IOException)
        {
            // The text carries no path: it may end up in a log.
            Failed?.Invoke(DecodeFailure);
        }
    }

    public async Task PreloadNext(string path, double volume)
    {
        await ClearNext();

        int generation;
        lock (_lock) generation = _generation;

        try
        {
            Slot slot = await Open(path, 0);
            slot.Target = Math.Clamp(volume, 0, 1);

            bool kept;
            lock (_lock)
            {
                // The loaded file was replaced, or the preload was dropped or asked for again, while this one opened: it is no longer anyone's next.
                kept = generation == _generation && _current is not null && _next is null;
                if (kept) _next = slot;
            }

            if (!kept)
            {
                ReleaseSafely(slot);
                return;
            }

            Listen(slot);
            UpdateFadeTimer();
        }
        catch (IOException)
        {
            // The loaded file plays on; it just has nothing after it that is ready.
        }
    }

    public Task ClearNext()
    {
        Slot? next;
        lock (_lock)
        {
            next = _next;
            _next = null;
            _fading = false;
            _generation++;
        }

        if (next is not null)
        {
            RestoreCurrentVolume();
            ReleaseSafely(next);
        }

        UpdateFadeTimer();

        return Task.CompletedTask;
    }

    public Task SetCrossfade(TimeSpan length)
    {
        lock (_lock) _crossfade = length < TimeSpan.Zero ? TimeSpan.Zero : length;

        UpdateFadeTimer();

        return Task.CompletedTask;
    }

    public Task Play()
    {
        Slot? current;
        Slot? next;
        lock (_lock)
        {
            current = _current;
            next = _fading ? _next : null;
            _resumeOnFocus = false;
        }

        if (current is null) return Task.CompletedTask;

        RequestFocus();
        current.Start();
        next?.Start();
        OnPlaybackStateChanged();

        return Task.CompletedTask;
    }

    public Task Pause()
    {
        lock (_lock) _resumeOnFocus = false;

        PauseSlots();
        AbandonFocus();

        return Task.CompletedTask;
    }

    private void PauseSlots()
    {
        Slot? current;
        Slot? next;
        lock (_lock)
        {
            current = _current;
            next = _fading ? _next : null;
        }

        current?.Pause();
        next?.Pause();
        OnPlaybackStateChanged();
    }

    public Task Seek(TimeSpan position)
    {
        // A jump is not a change of song: the fade, if one had started, is given up and the next file waits again.
        CancelFade();

        _current?.Seek(position);
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task SetVolume(double volume)
    {
        _volume = Math.Clamp(volume, 0, 1);

        Slot? current = _current;
        if (current is not null)
        {
            current.Target = _volume;
            lock (_lock)
            {
                if (!_fading) current.SetVolume(_volume);
            }
        }

        return Task.CompletedTask;
    }

    // Releasing the players lets go of the file handles, so the files can be deleted right after.
    public Task Stop()
    {
        Slot? current;
        Slot? next;
        lock (_lock)
        {
            current = _current;
            next = _next;
            _current = null;
            _next = null;
            _fading = false;
            _generation++;
            _resumeOnFocus = false;
        }

        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        _fadeTimer.Change(Timeout.Infinite, Timeout.Infinite);
        ReleaseSafely(current);
        ReleaseSafely(next);
        AbandonFocus();

        return Task.CompletedTask;
    }

    // A file is waited for until it is prepared, so its length is known and it can be sought at once.
    private static async Task<Slot> Open(string path, double volume)
    {
        AndroidMediaPlayer player = await MainThread.InvokeOnMainThreadAsync(() => new AndroidMediaPlayer());
        TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnPrepared(object? sender, EventArgs args) => ready.TrySetResult();

        void OnError(object? sender, AndroidMediaPlayer.ErrorEventArgs args)
        {
            ready.TrySetException(new IOException(DecodeFailure));
            args.Handled = true;
        }

        player.Prepared += OnPrepared;
        player.Error += OnError;
        try
        {
            player.SetAudioAttributes(new AudioAttributes.Builder()!.SetContentType(AudioContentType.Music)!.SetUsage(AudioUsageKind.Media)!.Build());
            player.SetDataSource(path);
            player.SetVolume((float)volume, (float)volume);
            // The processor stays awake while a file plays, so playback goes on with the screen off.
            player.SetWakeMode(Android.App.Application.Context, WakeLockFlags.Partial);
            player.PrepareAsync();
            await ready.Task;
        }
        catch (Exception exception) when (exception is not IOException)
        {
            // Java exceptions of a file that is missing or cannot be read: one kind for the callers, with no path in it.
            Release(player);
            throw new IOException(DecodeFailure, exception);
        }
        catch
        {
            Release(player);
            throw;
        }
        finally
        {
            player.Prepared -= OnPrepared;
            player.Error -= OnError;
        }

        return new(player) { Target = volume };
    }

    // Never while a fade step is using a player: the step holds _fadeLock for as long as it does.
    private void ReleaseSafely(Slot? slot)
    {
        if (slot is null) return;

        lock (_fadeLock) Release(slot.Player);
    }

    private static void Release(AndroidMediaPlayer player)
    {
        try
        {
            player.Reset();
            player.Release();
        }
        catch (IllegalStateException)
        {
            // Already released.
        }
    }

    private void Listen(Slot slot)
    {
        slot.Player.Completion += (_, _) => OnMediaEnded(slot);
        slot.Player.Error += (_, args) =>
        {
            args.Handled = true;
            OnMediaFailed(slot);
        };
    }

    // One end or failure counts for each player, and only while it is the current one: a late or repeated event of a player that was already replaced would otherwise end or fail whatever plays now.
    private bool Claim(Slot slot)
    {
        lock (_lock)
        {
            if (slot.Settled || !ReferenceEquals(slot, _current)) return false;

            slot.Settled = true;

            return true;
        }
    }

    private void OnMediaEnded(Slot slot)
    {
        if (!Claim(slot)) return;

        bool hasNext;
        lock (_lock) hasNext = _next is not null;

        if (hasNext) AdvanceToNext();
        else OnEnded();
    }

    private void OnMediaFailed(Slot slot)
    {
        Slot? dropped = null;
        lock (_lock)
        {
            if (ReferenceEquals(slot, _next))
            {
                dropped = _next;
                _next = null;
                _fading = false;
                _generation++;
            }
        }

        // The file that was opened ahead cannot be played: the loaded one plays on, and the player has nothing after it.
        if (dropped is not null)
        {
            // Let go of it away from its own event: a player is not released from inside its callback.
            _ = Task.Run(() =>
            {
                RestoreCurrentVolume();
                ReleaseSafely(dropped);
                UpdateFadeTimer();
            });
            return;
        }

        if (Claim(slot)) OnFailed();
    }

    // The preloaded file becomes the loaded one and plays, and the one that was loaded is let go of.
    private void AdvanceToNext()
    {
        Slot? old;
        Slot? next;
        lock (_lock)
        {
            old = _current;
            next = _next;
            if (next is null) return;

            _current = next;
            _next = null;
            _fading = false;
        }

        next.SetVolume(next.Target);
        next.Start();
        if (old is not null) _ = Task.Run(() => ReleaseSafely(old));
        UpdateFadeTimer();
        OnPlaybackStateChanged();
        Advanced?.Invoke();
    }

    // With a crossfade the next file starts while the loaded one has the length of the fade left, and the two volumes follow the curve until the loaded one is done.
    private void FadeStep()
    {
        lock (_fadeLock)
        {
            try
            {
                FadeStepCore();
            }
            catch (IllegalStateException)
            {
                // A player that was let go of while the step was reading it: the next step finds the new state.
            }
        }
    }

    private void FadeStepCore()
    {
        Slot? current;
        Slot? next;
        TimeSpan crossfade;
        lock (_lock)
        {
            current = _current;
            next = _next;
            crossfade = _crossfade;
        }

        if (current is null || next is null || crossfade <= TimeSpan.Zero) return;

        TimeSpan duration = current.Duration;
        if (duration <= TimeSpan.Zero) return;

        TimeSpan length = crossfade < duration ? crossfade : duration;
        TimeSpan remaining = duration - current.Position;
        if (remaining > length)
        {
            SleepFadeTimer(CrossfadeCurve.WaitBeforeFade(remaining, length));
            return;
        }

        if (remaining <= TimeSpan.Zero)
        {
            if (Claim(current)) AdvanceToNext();
            return;
        }

        bool started;
        lock (_lock)
        {
            started = _fading;
            _fading = true;
        }

        double progress = 1 - remaining / length;
        if (!started)
        {
            next.SetVolume(0);
            next.Start();
        }

        current.SetVolume(current.Target * CrossfadeCurve.OutVolume(progress));
        next.SetVolume(next.Target * CrossfadeCurve.InVolume(progress));
    }

    private void CancelFade()
    {
        Slot? next;
        lock (_lock)
        {
            if (!_fading) return;

            _fading = false;
            next = _next;
        }

        if (next is not null)
        {
            next.Pause();
            next.Seek(TimeSpan.Zero);
            next.SetVolume(0);
        }

        RestoreCurrentVolume();
    }

    private void RestoreCurrentVolume()
    {
        Slot? current = _current;
        current?.SetVolume(current.Target);
    }

    // Ticking at the fade's pace through a whole song costs enough processor for Android to end the app in the background.
    private void SleepFadeTimer(TimeSpan wait)
    {
        if (wait.TotalMilliseconds <= FadeIntervalMilliseconds) return;

        // Inside the lock, so a pause that is being handled stops the timer after this and not before it.
        lock (_lock)
        {
            if (IsPlaying) _fadeTimer.Change((int)wait.TotalMilliseconds, FadeIntervalMilliseconds);
        }
    }

    // The fade is followed closely, so its timer runs only while there is something to fade: the loaded file plays, a file is ready after it, and there is a crossfade.
    private void UpdateFadeTimer()
    {
        bool needed;
        lock (_lock) needed = _current is not null && _next is not null && _crossfade > TimeSpan.Zero && IsPlaying;

        _fadeTimer.Change(needed ? 0 : Timeout.Infinite, needed ? FadeIntervalMilliseconds : Timeout.Infinite);
    }

    private void OnPlaybackStateChanged()
    {
        // The position is reported about once a second while playing, not on every sample.
        _timer.Change(IsPlaying ? 0 : Timeout.Infinite, IsPlaying ? ChangedIntervalMilliseconds : Timeout.Infinite);
        UpdateFadeTimer();
        Changed?.Invoke();
    }

    private void OnEnded()
    {
        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        AbandonFocus();
        Ended?.Invoke();
    }

    private void OnFailed()
    {
        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        Failed?.Invoke(DecodeFailure);
    }

    private void RequestFocus()
    {
        if (_audioManager is null) return;

        _focusRequest ??= new AudioFocusRequestClass.Builder(AudioFocus.Gain)!.SetAudioAttributes(_attributes)!.SetOnAudioFocusChangeListener(this)!.Build();
        _audioManager.RequestAudioFocus(_focusRequest!);
    }

    private void AbandonFocus()
    {
        if (_audioManager is null || _focusRequest is null) return;

        _audioManager.AbandonAudioFocusRequest(_focusRequest);
    }

    // Another app wants the sound (a call, a navigation voice): playing stops, and goes on by itself when the loss was only for a moment.
    public void OnAudioFocusChange(AudioFocus focusChange)
    {
        switch (focusChange)
        {
            case AudioFocus.Gain:
                bool resume;
                lock (_lock)
                {
                    resume = _resumeOnFocus;
                    _resumeOnFocus = false;
                }

                if (resume) _ = Play();
                break;
            case AudioFocus.LossTransient:
            case AudioFocus.LossTransientCanDuck:
                lock (_lock) _resumeOnFocus = IsPlaying;
                PauseSlots();
                break;
            case AudioFocus.Loss:
                lock (_lock) _resumeOnFocus = false;
                PauseSlots();
                break;
        }
    }

    private sealed class NoisyReceiver(AudioPlayer owner) : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (intent?.Action == AudioManager.ActionAudioBecomingNoisy) owner.PauseForNoise();
        }
    }

    // One file open in a player: the player, its length, the volume it plays at before a fade, and whether its end or failure has been counted.
    private sealed class Slot
    {
        public Slot(AndroidMediaPlayer player)
        {
            Player = player;
            Duration = TimeSpan.FromMilliseconds(player.Duration);
        }

        public AndroidMediaPlayer Player { get; }

        public TimeSpan Duration { get; }

        public double Target { get; set; }

        public bool Settled { get; set; }

        public TimeSpan Position => Try(() => TimeSpan.FromMilliseconds(Player.CurrentPosition), TimeSpan.Zero);

        public bool IsPlaying => Try(() => Player.IsPlaying, false);

        public void Start() => Try(() => Player.Start());

        public void Pause() => Try(() => Player.Pause());

        public void Seek(TimeSpan position) => Try(() => Player.SeekTo((int)position.TotalMilliseconds));

        public void SetVolume(double volume) => Try(() => Player.SetVolume((float)volume, (float)volume));

        // A player that was released while it was being read or changed: its answer is gone with it.
        private static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (IllegalStateException) { }
        }

        private static T Try<T>(Func<T> function, T fallback)
        {
            try
            {
                return function();
            }
            catch (IllegalStateException)
            {
                return fallback;
            }
        }
    }
}
