using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeAudioPlayer : IAudioPlayer
{
    // Every call in order, as the method name, with the path or value where there is one.
    public List<string> CallList { get; } = [];

    // The calls about the file opened ahead and the crossfade, kept apart from CallList: they come from the background, in no fixed order with the others. A copy, taken under a lock.
    public List<string> PreloadCallList
    {
        get
        {
            lock (_preloadLock) return [.. _preloadCallList];
        }
    }

    private readonly Lock _preloadLock = new();
    private readonly List<string> _preloadCallList = [];

    public int PreloadCallListCount(Func<string, bool> predicate)
    {
        lock (_preloadLock) return _preloadCallList.Count(predicate);
    }

    private void Record(string call)
    {
        lock (_preloadLock) _preloadCallList.Add(call);
    }

    // The path of the file that is loaded now, null after Stop.
    public string? LoadedPath { get; private set; }

    public double Volume { get; private set; } = 1;

    public TimeSpan Position { get; set; }

    public TimeSpan Duration { get; set; }

    public bool IsPlaying { get; set; }

    // The file that was preloaded and has not been played or cleared yet.
    public string? PreloadedPath { get; private set; }

    public double PreloadedVolume { get; private set; }

    public TimeSpan Crossfade { get; private set; }

    // When set, Load raises Failed with this text instead of loading.
    public string? LoadFailure { get; set; }

    // When set, SetVolume waits for it, so a test can hold a start between the load and the play.
    public Task? VolumeGate { get; set; }

    // When set, Play waits for it before it starts, so a test can let something else happen in between.
    public Task? PlayGate { get; set; }

    public event Action? Changed;

    public event Action? Ended;

    public event Action? Advanced;

    public event Action<string>? Failed;

    public event Action? OutputLost;

    public void RaiseOutputLost()
    {
        IsPlaying = false;
        OutputLost?.Invoke();
    }

    public void RaiseEnded()
    {
        IsPlaying = false;
        Ended?.Invoke();
    }

    // The player goes on to the preloaded file by itself: it is the loaded one now and plays from its start.
    public void RaiseAdvanced()
    {
        LoadedPath = PreloadedPath ?? throw new InvalidOperationException("Nothing was preloaded.");
        Volume = PreloadedVolume;
        PreloadedPath = null;
        Position = TimeSpan.Zero;
        IsPlaying = true;
        Advanced?.Invoke();
    }

    public void RaiseChanged()
    {
        Changed?.Invoke();
    }

    public void RaiseFailed(string reason)
    {
        IsPlaying = false;
        Failed?.Invoke(reason);
    }

    public Task Load(string path)
    {
        CallList.Add($"Load {path}");
        PreloadedPath = null;

        if (LoadFailure is not null)
        {
            LoadedPath = null;
            Failed?.Invoke(LoadFailure);

            return Task.CompletedTask;
        }

        LoadedPath = path;
        Position = TimeSpan.Zero;
        IsPlaying = false;

        return Task.CompletedTask;
    }

    public async Task Play()
    {
        CallList.Add("Play");
        if (PlayGate is not null) await PlayGate;
        IsPlaying = LoadedPath is not null;
        Changed?.Invoke();
    }

    public Task PreloadNext(string path, double volume)
    {
        Record($"PreloadNext {path}");
        PreloadedPath = path;
        PreloadedVolume = volume;

        return Task.CompletedTask;
    }

    public Task ClearNext()
    {
        Record("ClearNext");
        PreloadedPath = null;

        return Task.CompletedTask;
    }

    public Task SetCrossfade(TimeSpan length)
    {
        Record($"SetCrossfade {length.TotalSeconds}");
        Crossfade = length;

        return Task.CompletedTask;
    }

    public Task Pause()
    {
        CallList.Add("Pause");
        IsPlaying = false;
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task Seek(TimeSpan position)
    {
        CallList.Add($"Seek {position}");
        Position = position;
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public async Task SetVolume(double volume)
    {
        CallList.Add($"SetVolume {volume}");
        Volume = volume;
        if (VolumeGate is not null) await VolumeGate;
    }

    public Task Stop()
    {
        CallList.Add("Stop");
        PreloadedPath = null;
        LoadedPath = null;
        IsPlaying = false;
        Position = TimeSpan.Zero;

        return Task.CompletedTask;
    }
}
