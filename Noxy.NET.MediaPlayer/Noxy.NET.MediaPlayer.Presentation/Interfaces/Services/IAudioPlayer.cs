namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// The only contract that knows about a sound device. One file plays at a time, from a path in the file store, and the file after it can be opened ahead of time so the change is gapless or a crossfade. The platform implementations live in the App.
public interface IAudioPlayer
{
    // The file's position or length changed, or it started or stopped playing. At most about once a second while playing.
    event Action? Changed;

    // The loaded file played to its end and nothing was preloaded.
    event Action? Ended;

    // The player went on to the file that was preloaded, by itself, at the end of the one before (or while crossfading into it). That file is the loaded one now, and is playing.
    event Action? Advanced;

    // The file could not be opened or decoded. The text says why and holds no path.
    event Action<string>? Failed;

    // The output went away (headphones pulled out or disconnected) and the player paused itself. Nothing that was about to play may start.
    event Action? OutputLost;

    TimeSpan Position { get; }

    TimeSpan Duration { get; }

    bool IsPlaying { get; }

    // Replaces whatever was loaded, and drops the preloaded file. A path from IFileStore.GetPath. Does not start playing.
    Task Load(string path);

    Task Play();

    Task Pause();

    Task Seek(TimeSpan position);

    // Opens the file that comes after the loaded one, paused, so the player can go on to it without a gap. The volume is the one it plays at (0 to 1). Replaces an earlier preload. A path from IFileStore.GetPath.
    Task PreloadNext(string path, double volume);

    // Lets go of the preloaded file, if there is one, so it can be written or deleted.
    Task ClearNext();

    // How long the end of one file fades into the start of the preloaded one. Zero is no overlap: the next file starts when the loaded one ends.
    Task SetCrossfade(TimeSpan length);

    // 0 to 1.
    Task SetVolume(double volume);

    // Stops and releases the file and the preloaded one, so they can be deleted.
    Task Stop();
}
