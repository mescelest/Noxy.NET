using System.Runtime.InteropServices;
using Windows.Media.Playback;
using Windows.Storage;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;
using WindowsMediaPlayer = Windows.Media.Playback.MediaPlayer;
using WindowsMediaSource = Windows.Media.Core.MediaSource;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.WindowsApp.Services;

public class AudioPlayer : IAudioPlayer
{
    private const int ChangedIntervalMilliseconds = 1000;
    private const int FadeIntervalMilliseconds = 50;
    private const string DecodeFailure = "The file could not be played.";

    private readonly Lock _lock = new();
    private readonly Timer _timer;
    private readonly Timer _fadeTimer;

    // The file that plays and the one opened ahead of it, paused. Under _lock when they are replaced.
    private Slot? _current;
    private Slot? _next;
    private double _volume = 1;
    private TimeSpan _crossfade;

    // Both files play and their volumes are on the curve. Under _lock.
    private bool _fading;

    // Counts every time the preloaded file is dropped or the loaded one replaced, so a file that was still opening when that happened is not kept afterwards. Under _lock.
    private int _generation;

    // A fade step and the letting go of a player never overlap: a step that already holds a player cannot touch it after it was disposed.
    private readonly Lock _fadeLock = new();

    // A position asked for before the file was opened: it cannot be set yet, and is applied when it opens. Under _lock.
    private TimeSpan? _pendingSeek;

    private readonly AudioOutputStore _storeOutput;

    public AudioPlayer(AudioOutputStore storeOutput)
    {
        _storeOutput = storeOutput;
        _storeOutput.Changed += ApplyOutput;
        _timer = new(_ => Changed?.Invoke(), null, Timeout.Infinite, Timeout.Infinite);
        _fadeTimer = new(_ => FadeStep(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public event Action? Changed;

    public event Action? Ended;

    public event Action? Advanced;

    public event Action<string>? Failed;

    // Not watched for on Windows.
    public event Action? OutputLost { add { } remove { } }

    // A position still waiting for the file to open counts as the position: what is reported to the other devices of a session must not be the start of the file.
    public TimeSpan Position
    {
        get
        {
            lock (_lock)
            {
                if (_pendingSeek is { } pending) return pending;
            }

            return _current?.Player.PlaybackSession.Position ?? TimeSpan.Zero;
        }
    }

    public TimeSpan Duration => _current?.Player.PlaybackSession.NaturalDuration ?? TimeSpan.Zero;

    public bool IsPlaying => _current?.Player.PlaybackSession.PlaybackState == MediaPlaybackState.Playing;

    public async Task Load(string path)
    {
        await Stop();

        try
        {
            Slot slot = await Open(path, _volume);

            // The player is the current one before its events are listened to, or an early event would look stale.
            lock (_lock)
            {
                _current = slot;
                _pendingSeek = null;
            }

            Listen(slot);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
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
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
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
        Slot? next;
        lock (_lock) next = _fading ? _next : null;

        _current?.Player.Play();
        next?.Player.Play();

        return Task.CompletedTask;
    }

    public Task Pause()
    {
        Slot? current;
        Slot? next;
        lock (_lock)
        {
            current = _current;
            next = _fading ? _next : null;
        }

        current?.Player.Pause();
        next?.Player.Pause();

        return Task.CompletedTask;
    }

    public Task Seek(TimeSpan position)
    {
        // A jump is not a change of song: the fade, if one had started, is given up and the next file waits again.
        CancelFade();

        if (_current is { } slot)
        {
            // Before the file is opened the position is not taken: it is kept and applied when it opens.
            if (slot.Player.PlaybackSession.CanSeek) slot.Player.PlaybackSession.Position = position;
            else
                lock (_lock)
                    _pendingSeek = position;
        }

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
                if (!_fading) current.Player.Volume = _volume;
            }
        }

        return Task.CompletedTask;
    }

    // Disposing the players and the sources lets go of the file handles, so the files can be deleted right after.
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
            _pendingSeek = null;
        }

        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        _fadeTimer.Change(Timeout.Infinite, Timeout.Infinite);
        ReleaseSafely(current);
        ReleaseSafely(next);

        return Task.CompletedTask;
    }

    private async Task<Slot> Open(string path, double volume)
    {
        StorageFile file = await StorageFile.GetFileFromPathAsync(path);
        WindowsMediaSource source = WindowsMediaSource.CreateFromStorageFile(file);
        WindowsMediaPlayer player = new() { Source = new MediaPlaybackItem(source), AutoPlay = false, Volume = volume };
        // The keys belong to the window-level controls (MediaKeyService), which exist whether a file is loaded.
        player.CommandManager.IsEnabled = false;

        // Read each time: the device may have been plugged in or out since.
        await _storeOutput.GetList();
        SetOutput(player);

        return new(player, source) { Target = volume };
    }

    // The loaded file and the one after it move to the output that was just chosen.
    private void ApplyOutput()
    {
        lock (_fadeLock)
        {
            if (_current is { } current) SetOutput(current.Player);
            if (_next is { } next) SetOutput(next.Player);
        }
    }

    private void SetOutput(WindowsMediaPlayer player)
    {
        try
        {
            player.AudioDevice = _storeOutput.Selected;
        }
        catch (Exception exception) when (exception is ArgumentException or COMException)
        {
            // The device went away just now: the player stays where it is.
        }
    }

    // Never while a fade step is using a player: the step holds _fadeLock for as long as it does.
    private void ReleaseSafely(Slot? slot)
    {
        lock (_fadeLock) Release(slot);
    }

    private static void Release(Slot? slot)
    {
        if (slot is null) return;

        slot.Player.Pause();
        slot.Player.Dispose();
        slot.Source.Dispose();
    }

    private void Listen(Slot slot)
    {
        slot.Player.MediaEnded += (_, _) => OnMediaEnded(slot);
        slot.Player.MediaFailed += (_, _) => OnMediaFailed(slot);
        slot.Player.MediaOpened += (_, _) =>
        {
            TimeSpan? pending = null;
            lock (_lock)
            {
                if (ReferenceEquals(slot, _current))
                {
                    pending = _pendingSeek;
                    _pendingSeek = null;
                }
            }

            if (pending is { } position) slot.Player.PlaybackSession.Position = position;

            Changed?.Invoke();
        };
        slot.Player.PlaybackSession.PlaybackStateChanged += (_, _) =>
        {
            if (ReferenceEquals(slot, _current)) OnPlaybackStateChanged();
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
            // Let go of it away from its own event: a player is not disposed from inside its callback.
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
            _pendingSeek = null;
        }

        next.Player.Volume = next.Target;
        next.Player.Play();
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
            catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException or COMException)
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

        TimeSpan duration = current.Player.PlaybackSession.NaturalDuration;
        if (duration <= TimeSpan.Zero) return;

        TimeSpan length = crossfade < duration ? crossfade : duration;
        TimeSpan remaining = duration - current.Player.PlaybackSession.Position;
        if (remaining > length) return;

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
            next.Player.Volume = 0;
            next.Player.Play();
        }

        current.Player.Volume = current.Target * CrossfadeCurve.OutVolume(progress);
        next.Player.Volume = next.Target * CrossfadeCurve.InVolume(progress);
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
            next.Player.Pause();
            next.Player.PlaybackSession.Position = TimeSpan.Zero;
            next.Player.Volume = 0;
        }

        RestoreCurrentVolume();
    }

    private void RestoreCurrentVolume()
    {
        Slot? current = _current;
        if (current is not null) current.Player.Volume = current.Target;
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
        Ended?.Invoke();
    }

    private void OnFailed()
    {
        _timer.Change(Timeout.Infinite, Timeout.Infinite);
        Failed?.Invoke(DecodeFailure);
    }

    // One file open in a player: the player, its source, the volume it plays at before a fade, and whether its end or failure has been counted.
    private sealed class Slot(WindowsMediaPlayer player, WindowsMediaSource source)
    {
        public WindowsMediaPlayer Player { get; } = player;

        public WindowsMediaSource Source { get; } = source;

        public double Target { get; set; }

        public bool Settled { get; set; }
    }
}
