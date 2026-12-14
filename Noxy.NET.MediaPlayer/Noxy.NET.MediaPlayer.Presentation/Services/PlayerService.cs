using System.Text.Json;
using Microsoft.Extensions.Logging;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class PlayerService(
    IAudioPlayer playerAudio,
    IDownloadService serviceDownload,
    IFileStore storeFile,
    IMetadataStore storeMetadata,
    ISyncService serviceSync,
    IVolumeStore storeVolume,
    IQueueService serviceQueue,
    IQueueSourceService serviceQueueSource,
    ISettingService serviceSetting,
    IApiClient clientApi,
    IFileUseService serviceFileUse,
    IDelay delay,
    ILogger<PlayerService> logger) : IPlayerService
{
    // Past this much of the current item, Previous starts it again instead of going back.
    private static readonly TimeSpan RestartAfter = TimeSpan.FromSeconds(3);

    private readonly Lock _lock = new();

    // The state below is guarded by _lock; nothing awaits while holding it. Every change to what should play bumps _version, so a play that was overtaken (by a Next, a Clear, another start) notices after each await and gives up.
    private readonly HashSet<Guid> _failedSet = [];
    private readonly Dictionary<Guid, FileSyncStateEnum> _stateMap = [];
    private int _version;
    private int _releasedVersion;
    private bool _wired;
    private bool _waiting;

    // The item whose file the audio player has opened ahead, that file, and the volume it was given; the file a tag write has taken away for now; the time the player was last told for the crossfade. Under _lock.
    private Guid? _preloadedItemID;
    private Guid? _preloadedMediaFileID;
    private double _preloadedVolume;
    private Guid? _preloadReleasedMediaFileID;
    private TimeSpan? _crossfadeSent;
    private readonly SemaphoreSlim _preloadGate = new(1, 1);

    private bool _loaded;

    // The song in the audio player. The queue can be replaced under it (a session that was joined), and then it is not the one to resume.
    private Guid _loadedMediaFileID;

    // The play that loaded that song. A newer one that has begun (the queue moves on before the old file is let go of) means the loaded song is on its way out and the queue's current one is on its way in: neither is a paused file to let go of for a tag write.
    private int _loadedVersion;

    // A play was asked for and no pause since. The device reports Playing only after it has opened and buffered the file, a moment after Play returned, so this, not the device, tells a file that is about to play from one that is paused: a tag write must not let go of it.
    private bool _isPlayRequested;

    // The start that was under way when the output went away: it loads its file and does not play it.
    private int? _silencedVersion;

    // The file was let go of for a tag write and has not been loaded again; a play that was asked for meanwhile makes the reload play.
    private bool _isReleased;
    private bool _playAfterReload;

    // Where the song is while its file is away for a tag write: the audio player, closed or just loaded again, says the start.
    private TimeSpan? _heldPosition;
    private bool _loadFailed;
    private double _volume = 1;
    private bool _volumeLoaded;
    private bool _positionJumped;
    private int _repeatPassCount;
    private ShuffleModeEnum _shuffle = ShuffleModeEnum.Off;
    private RepeatModeEnum _repeat = RepeatModeEnum.No;

    // A mode the user changed that the server has not been told of yet: what the screen shows is then the user's, not the stored one. Guarded by _lock.
    private readonly PendingMode _shufflePending = new();
    private readonly PendingMode _repeatPending = new();

    private Action? _changed;

    // Subscribing wires the player to the queue, the downloads and the settings, so a device that only watches (a controller) still hears of changes before it ever plays.
    public event Action? Changed
    {
        add
        {
            lock (_lock) _changed += value;
            EnsureWired();
        }
        remove
        {
            lock (_lock) _changed -= value;
        }
    }

    // A song that plays outside the queue (the lyrics editor), what the queue had as current and where it was; under _lock.
    private QueueItem? _temporaryItem;
    private QueueItem? _restoreItem;
    private TimeSpan _restorePosition;

    public QueueItem? Current
    {
        get
        {
            lock (_lock)
            {
                if (_temporaryItem is { } temporary) return temporary;
            }

            return serviceQueue.Queue.Current;
        }
    }

    public bool IsTemporary
    {
        get
        {
            lock (_lock) return _temporaryItem is not null;
        }
    }

    public Guid? TemporaryMediaFileID
    {
        get
        {
            lock (_lock) return _temporaryItem?.MediaFileID;
        }
    }

    // A deliberate new play of the queue replaces the temporary song: nothing is restored.
    private void DropTemporary()
    {
        lock (_lock)
        {
            _temporaryItem = null;
            _restoreItem = null;
        }
    }

    public LiveQueue Queue => serviceQueue.Queue;

    public bool IsPlaying => playerAudio.IsPlaying;

    public bool IsDisabled => Current is null;

    public TimeSpan Position
    {
        get
        {
            lock (_lock)
            {
                if (_heldPosition is { } held) return held;
            }

            return playerAudio.Position;
        }
    }

    public TimeSpan Duration => playerAudio.Duration;

    public double Volume
    {
        get
        {
            lock (_lock) return _volume;
        }
    }

    public bool IsWaiting
    {
        get
        {
            lock (_lock) return _waiting;
        }
    }

    public ShuffleModeEnum Shuffle
    {
        get
        {
            lock (_lock) return _shuffle;
        }
    }

    public RepeatModeEnum Repeat
    {
        get
        {
            lock (_lock) return _repeat;
        }
    }

    public Guid? PlaylistID => serviceQueue.Queue.Source?.PlaylistID;

    public bool PositionJumped
    {
        get
        {
            lock (_lock) return _positionJumped;
        }
        set
        {
            lock (_lock) _positionJumped = value;
        }
    }

    public FileSyncStateEnum StateOf(QueueItem item)
    {
        lock (_lock) return _failedSet.Contains(item.ItemID) ? FileSyncStateEnum.Failed : _stateMap.GetValueOrDefault(item.MediaFileID, FileSyncStateEnum.NotDownloaded);
    }

    #region -- Starting --

    public async Task StartLibrary(Guid mediaFileID, LibrarySortEnum sort, bool descending, string search)
    {
        await StartSource(new() { Kind = QueueSourceKindEnum.Library, PlaylistID = null, Sort = sort, Descending = descending, Search = search }, mediaFileID);
    }

    public async Task StartMetadata(QueueSourceKindEnum kind, Guid metadataID, Guid mediaFileID, LibrarySortEnum sort, bool descending, string search)
    {
        if (kind is not (QueueSourceKindEnum.Artist or QueueSourceKindEnum.Album or QueueSourceKindEnum.Genre)) throw new ArgumentOutOfRangeException(nameof(kind), kind, "Only an artist, an album or a genre can be started.");

        await StartSource(new() { Kind = kind, PlaylistID = null, MetadataID = metadataID, Sort = sort, Descending = descending, Search = search }, mediaFileID);
    }

    public async Task StartPlaylist(Guid playlistID, Guid? startEntryID = null)
    {
        if (await StartSource(new() { Kind = QueueSourceKindEnum.Playlist, PlaylistID = playlistID, Sort = LibrarySortEnum.Title, Descending = false, Search = string.Empty }, startEntryID)) await ReportPlaylistPlayed(playlistID);
    }

    public async Task PlayTemporary(Guid mediaFileID)
    {
        EnsureWired();

        int version;
        lock (_lock)
        {
            // Only the first call remembers: a second song swaps the first and the queue's item is still what is restored.
            if (_temporaryItem is null)
            {
                _restoreItem = serviceQueue.Queue.Current;
                _restorePosition = _loaded ? playerAudio.Position : TimeSpan.Zero;
            }

            _temporaryItem = new(Guid.NewGuid(), mediaFileID);
            version = BeginNewPlay();
        }

        await RefreshStates();
        await StartCurrent(version);
    }

    public async Task EndTemporary()
    {
        EnsureWired();

        QueueItem? restore;
        TimeSpan position;
        int version;
        lock (_lock)
        {
            if (_temporaryItem is null) return;

            restore = _restoreItem;
            position = _restorePosition;
            _temporaryItem = null;
            _restoreItem = null;
            version = BeginNewPlay();
        }

        // With nothing current the start stops the player. The queue may have moved on meanwhile: then its current item is loaded, from its start.
        await StartCurrent(version, play: false);

        QueueItem? current = serviceQueue.Queue.Current;
        bool isRestored;
        lock (_lock) isRestored = _loaded && version == _version && restore is not null && current?.ItemID == restore.ItemID;
        if (isRestored) await playerAudio.Seek(position);

        _changed?.Invoke();
    }

    public async Task PlayCurrent()
    {
        EnsureWired();
        DropTemporary();
        if (Current is null) return;

        int version;
        lock (_lock) version = BeginNewPlay();

        await RefreshModes();
        await RefreshStates();
        await StartCurrent(version);
    }

    private async Task<bool> StartSource(ResponseQueueSource source, Guid? startID)
    {
        EnsureWired();
        DropTemporary();

        // The mode the user chose, also while the server has not heard of it yet: the stored setting can still be the old one.
        await RefreshModes();
        ShuffleModeEnum shuffle = Shuffle;
        if (!await serviceQueue.StartSource(source, startID, shuffle)) return false;

        int version;
        lock (_lock)
        {
            _failedSet.Clear();
            _repeatPassCount = 0;
            version = BeginNewPlay();
        }

        await RefreshModes();
        await RefreshStates();
        await StartCurrent(version);

        return true;
    }

    // The playlist's "last played" is the server's to keep; a device that cannot reach it just plays on.
    private async Task ReportPlaylistPlayed(Guid playlistID)
    {
        try
        {
            await clientApi.MarkPlaylistPlayed(playlistID);
        }
        catch (Exception exception) when (exception.IsOfflineFailure || exception is ApiException)
        {
            logger.LogWarning("A playlist could not be reported as played ({ExceptionType}).", exception.GetType().Name);
        }
    }

    #endregion -- Starting --

    #region -- Controls --

    public async Task Pause()
    {
        if (!IsLoaded) return;

        lock (_lock) _isPlayRequested = false;
        await playerAudio.Pause();
        _changed?.Invoke();
    }

    public async Task Unload()
    {
        await StopPlayback();
    }

    public async Task<bool> Resume()
    {
        bool isStale;
        Guid? currentID = Current?.MediaFileID;
        lock (_lock) isStale = (_loaded || _isReleased) && currentID is not null && currentID != _loadedMediaFileID;
        if (isStale)
        {
            await PlayCurrent();
            return true;
        }

        lock (_lock)
        {
            // Let go of for a tag write: the reload plays, so the request is not lost.
            if (_isReleased)
            {
                _playAfterReload = true;
                return true;
            }

            if (!_loaded) return false;

            _isPlayRequested = true;
        }

        await playerAudio.Play();

        // A write may have let go of the file between the check and the play, which stops what was just started.
        lock (_lock)
        {
            if (_isReleased) _playAfterReload = true;
        }

        _changed?.Invoke();

        return true;
    }

    public async Task Seek(TimeSpan position)
    {
        if (!IsLoaded) return;

        await playerAudio.Seek(position);
        lock (_lock) _positionJumped = true;
        _changed?.Invoke();
    }

    public async Task Next()
    {
        EnsureWired();
        if (Current is null || IsTemporary) return;

        QueueItem? next = await FindNext();
        if (next is null) return;

        int version;
        lock (_lock) version = BeginNewPlay();

        await serviceQueue.Apply(new() { Edit = QueueEditEnum.Advance, Item = next });
        await StartCurrent(version);
    }

    public async Task JumpTo(Guid itemID, bool keepSkipped)
    {
        EnsureWired();
        if (IsTemporary) return;

        ResponseQueue queue = serviceQueue.GetSnapshot();
        QueueItem? ahead = queue.UserQueueList.Concat(queue.SourceList).FirstOrDefault(x => x.ItemID == itemID);
        QueueItem? behind = queue.HistoryList.FirstOrDefault(x => x.ItemID == itemID);
        QueueEdit? edit = ahead is not null
            ? new() { Edit = QueueEditEnum.Advance, Item = ahead, KeepSkipped = keepSkipped }
            : behind is not null
                ? new() { Edit = QueueEditEnum.Previous, Item = behind, KeepSkipped = keepSkipped }
                : null;
        if (edit is null) return;

        int version;
        lock (_lock) version = BeginNewPlay();

        await serviceQueue.Apply(edit);
        await StartCurrent(version);
    }

    public async Task Previous()
    {
        EnsureWired();
        if (Current is not { } current) return;

        // The temporary song only starts again: there is nothing before it.
        if (IsTemporary)
        {
            await Seek(TimeSpan.Zero);
            return;
        }

        // A media file that was deleted while it plays only ever restarts: going back would put it into the queue again.
        bool deleted = await storeMetadata.GetMediaFile(current.MediaFileID) is null;
        if (!deleted && Position <= RestartAfter && LastPlayed() is { } previous)
        {
            int version;
            lock (_lock) version = BeginNewPlay();

            await serviceQueue.Apply(new() { Edit = QueueEditEnum.Previous, Item = previous });
            await StartCurrent(version);
            return;
        }

        if (!IsLoaded) return;

        await playerAudio.Seek(TimeSpan.Zero);
        lock (_lock) _isPlayRequested = true;
        await playerAudio.Play();
        lock (_lock) _positionJumped = true;
        _changed?.Invoke();
    }

    // The last item of the history that did not fail; null when there is none.
    private QueueItem? LastPlayed()
    {
        List<QueueItem> historyList = serviceQueue.GetSnapshot().HistoryList;
        lock (_lock) return historyList.LastOrDefault(x => !_failedSet.Contains(x.ItemID));
    }

    // The mode changes on screen and in the queue at once; the server hears of it after a pause, and only of the last change.
    public async Task SetShuffle(ShuffleModeEnum shuffle)
    {
        EnsureWired();

        // The mode and the pending mark change together, or a refresh of the stored modes could slip in between and take the change back.
        lock (_lock)
        {
            _shuffle = shuffle;
            _shufflePending.IsPending = true;
        }

        _changed?.Invoke();
        SaveLater(_shufflePending, SettingKey.Shuffle, shuffle.ToString());

        await serviceQueue.Regenerate(shuffle);
    }

    public Task SetRepeat(RepeatModeEnum repeat)
    {
        EnsureWired();

        lock (_lock)
        {
            _repeat = repeat;
            _repeatPending.IsPending = true;
        }

        _changed?.Invoke();
        SaveLater(_repeatPending, SettingKey.Repeat, repeat.ToString());

        return Task.CompletedTask;
    }

    // A later change of the same mode takes over: the earlier wait ends and sends nothing. When the newest one has been answered, the screen follows the stored value again, which also takes back a change the server refused.
    private void SaveLater(PendingMode mode, string key, string value)
    {
        CancellationTokenSource source = new();
        CancellationTokenSource? previous;
        lock (_lock)
        {
            previous = mode.Source;
            mode.Source = source;
            mode.IsPending = true;
        }

        previous?.Cancel();

        _ = Guard(async () =>
        {
            try
            {
                await delay.Wait(TimeSpan.FromMilliseconds(PresentationConstants.ModeSaveMilliseconds), source.Token);
                await serviceSetting.Update(key, JsonSerializer.SerializeToElement(value));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                // The type only: the message is not ours to log blindly.
                logger.LogWarning("A player mode could not be saved on the server ({ExceptionType}).", exception.GetType().Name);
            }

            lock (_lock)
            {
                if (!ReferenceEquals(mode.Source, source)) return;

                mode.IsPending = false;
            }

            await RefreshModes();
        });
    }

    public async Task Clear()
    {
        EnsureWired();
        DropTemporary();

        lock (_lock)
        {
            _failedSet.Clear();
            BeginNewPlay();
        }

        await serviceQueue.Clear();
        await StopPlayback();
    }

    #endregion -- Controls --

    #region -- Volume --

    // The volume belongs to the device: applied at once and kept in the device's own store, so it survives a restart. A save that fails does not undo the volume.
    public async Task SetVolume(double volume)
    {
        double clamped = await ApplyVolume(volume);

        try
        {
            await storeVolume.SetVolume((int)Math.Round(clamped * 100));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The exception type only, as everywhere else: its message is not ours to log blindly.
            logger.LogWarning("The volume could not be saved on the device ({ExceptionType}).", exception.GetType().Name);
        }
    }

    // A step of a drag changes the sound at once and writes nothing: the file would be rewritten for every step. The user has still set a volume on this device, so a stored one does not replace it.
    public async Task PreviewVolume(double volume)
    {
        await ApplyVolume(volume);
    }

    private async Task<double> ApplyVolume(double volume)
    {
        double clamped = Math.Clamp(volume, 0, 1);
        lock (_lock)
        {
            _volume = clamped;
            _volumeLoaded = true;
        }

        await playerAudio.SetVolume(await OutputVolume(Current?.MediaFileID, clamped));
        _changed?.Invoke();

        return clamped;
    }

    // Reads the stored volume once, so Volume is right before anything has played. A volume the user already set on this device wins.
    public async Task LoadVolume()
    {
        await ResolveVolume();
        _changed?.Invoke();
    }

    // The volume the audio player is given for a file: the user's volume, evened out by the loudness measured for the file when the user has that on. Like the volume itself it is cosmetic, so a setting or a file that cannot be read leaves the user's volume as it is.
    private async Task<double> OutputVolume(Guid? mediaFileID, double userVolume)
    {
        if (mediaFileID is not { } id) return userVolume;

        try
        {
            if (!await serviceSetting.GetNormalizeVolume()) return userVolume;

            ResponseMediaFile? media = await storeMetadata.GetMediaFile(id);

            return PlaybackGain.From(media?.LoudnessLufs, await serviceSetting.GetLoudnessTarget()).Apply(userVolume);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning("The loudness of a file could not be applied ({ExceptionType}).", exception.GetType().Name);

            return userVolume;
        }
    }

    // The volume is cosmetic: a stored value that cannot be read must never stop a media file from playing.
    private async Task<double> ResolveVolume()
    {
        lock (_lock)
        {
            if (_volumeLoaded) return _volume;
        }

        int stored;
        try
        {
            stored = await storeVolume.GetVolume();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "The stored volume could not be read.");
            lock (_lock) return _volume;
        }

        lock (_lock)
        {
            if (_volumeLoaded) return _volume;

            _volume = Math.Clamp(stored, 0, 100) / 100.0;
            _volumeLoaded = true;

            return _volume;
        }
    }

    #endregion -- Volume --

    #region -- Playing the current item --

    public bool IsLoaded
    {
        get
        {
            lock (_lock) return _loaded;
        }
    }

    // Under _lock. Whatever was starting is overtaken.
    private int BeginNewPlay()
    {
        _waiting = false;
        _isPlayRequested = false;
        _isReleased = false;
        _playAfterReload = false;
        _heldPosition = null;

        return ++_version;
    }

    // The next item that can play: the user queue first, then the source part; a failed item is stepped over. When the queue ran out the repeat mode may append the source again. Null when nothing is left.
    private async Task<QueueItem?> FindNext()
    {
        return FirstPlayable() ?? await AppendRepeat();
    }

    private QueueItem? FirstPlayable()
    {
        ResponseQueue queue = serviceQueue.GetSnapshot();
        lock (_lock) return queue.UserQueueList.Concat(queue.SourceList).FirstOrDefault(x => !_failedSet.Contains(x.ItemID));
    }

    // Repeat Once appends the source once more, Forever each time it ends; the pass is built again, so a shuffle comes out in a new order. A source that has been emptied ends the queue instead.
    private async Task<QueueItem?> AppendRepeat()
    {
        ResponseQueueSource? source = serviceQueue.Queue.Source;
        if (source is null) return null;

        RepeatModeEnum repeat = await serviceSetting.GetRepeat();
        lock (_lock)
        {
            if (repeat == RepeatModeEnum.No || (repeat == RepeatModeEnum.Once && _repeatPassCount >= 1)) return null;
        }

        List<QueueItem>? pass = await serviceQueueSource.Build(source, await serviceSetting.GetShuffle(), null);
        if (pass is null || pass.Count == 0) return null;

        // A playlist entry is already in the queue's history under its own ID, and an ID may appear only once: each repeated item is new.
        List<QueueItem> fresh = pass.Select(x => new QueueItem(Guid.NewGuid(), x.MediaFileID)).ToList();
        await serviceQueue.Apply(new() { Edit = QueueEditEnum.RegenerateSource, ItemList = [.. fresh] });
        lock (_lock) _repeatPassCount++;

        return fresh[0];
    }

    // Plays the queue's current item (or only loads it, paused, when play is false): stops what was playing (so its file is released), gets the file onto the device if it is missing, loads it and plays. An item that cannot play is marked failed and the next one is tried.
    private async Task StartCurrent(int version, bool play = true, bool prepare = true)
    {
        while (true)
        {
            QueueItem? item;
            lock (_lock)
            {
                if (version != _version) return;

                item = _temporaryItem ?? serviceQueue.Queue.Current;
            }

            if (item is null)
            {
                await StopPlayback();
                return;
            }

            // From here the file is the player's: a tag write must not swap it while it downloads, loads or plays. A write that is already under way is waited for.
            await serviceFileUse.Use(item.MediaFileID);
            lock (_lock)
            {
                if (version != _version) return;
            }

            await playerAudio.Stop();
            lock (_lock) _loaded = false;
            ForgetPreload();
            _changed?.Invoke();

            string? path = null;
            if (await storeMetadata.GetMediaFile(item.MediaFileID) is not null)
            {
                path = await storeFile.GetPath(item.MediaFileID);
                if (path is null) path = await Download(item.MediaFileID, version);
                if (version != _version) return;
            }

            if (path is null)
            {
                QueueItem? next;
                lock (_lock) _failedSet.Add(item.ItemID);

                // A temporary song that cannot play is not stepped over: the queue is not its to move.
                if (IsTemporary)
                {
                    await serviceFileUse.Use(null);
                    _changed?.Invoke();
                    return;
                }

                next = FirstPlayable();
                if (next is null)
                {
                    await serviceFileUse.Use(null);
                    _changed?.Invoke();
                    return;
                }

                await serviceQueue.Apply(new() { Edit = QueueEditEnum.Advance, Item = next });
                continue;
            }

            // The file is here and the player holds it: what has to be done to it first (its tags written) is done before it plays, so nothing swaps it under the player afterwards.
            if (prepare && PrepareFile is { } prepareFile)
            {
                lock (_lock) _waiting = true;
                _changed?.Invoke();

                try
                {
                    await prepareFile(item.MediaFileID);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogWarning("A file could not be prepared before it played ({ExceptionType}).", exception.GetType().Name);
                }

                bool overtaken;
                lock (_lock)
                {
                    overtaken = version != _version;
                    if (!overtaken) _waiting = false;
                }

                if (overtaken) return;
            }

            lock (_lock) _loadFailed = false;
            await playerAudio.Load(path);

            // A load that failed is moved on from by the failure handler; an overtaken play must not start the file.
            lock (_lock)
            {
                if (_loadFailed || version != _version) return;

                _loaded = true;
                _loadedMediaFileID = item.MediaFileID;
                _loadedVersion = version;
                _isPlayRequested = play && _silencedVersion != version;
            }

            await playerAudio.SetVolume(await OutputVolume(item.MediaFileID, await ResolveVolume()));
            if (play && _silencedVersion != version) await playerAudio.Play();
            _changed?.Invoke();

            await Prefetch();
            Fire(Preload);
            return;
        }
    }

    private async Task<string?> Download(Guid mediaFileID, int version)
    {
        lock (_lock) _waiting = true;
        _changed?.Invoke();

        bool onDevice = await serviceDownload.EnsureOnDevice(mediaFileID);

        lock (_lock)
        {
            if (version == _version) _waiting = false;
        }

        _changed?.Invoke();

        return onDevice && version == _version ? await storeFile.GetPath(mediaFileID) : null;
    }

    // The files of the next items (as many as the PrefetchCount setting says) that are not on the device yet are asked for. Nothing beyond that window is started.
    private async Task Prefetch()
    {
        int count = await serviceSetting.GetPrefetchCount();
        if (count <= 0) return;

        ResponseQueue queue = serviceQueue.GetSnapshot();
        List<Guid> windowList;
        lock (_lock) windowList = queue.UserQueueList.Concat(queue.SourceList).Where(x => !_failedSet.Contains(x.ItemID)).Select(x => x.MediaFileID).Distinct().Take(count).ToList();

        List<Guid> missingList = [];
        foreach (Guid id in windowList)
        {
            if (await storeMetadata.GetMediaFile(id) is not null && await storeFile.GetPath(id) is null) missingList.Add(id);
        }

        if (missingList.Count > 0) await serviceDownload.Enqueue(missingList);
    }

    #region -- Opening the next file ahead --

    // The file of the next playable item is opened ahead by the audio player, so the change to it is gapless or a crossfade. Nothing is opened when the file is not on the device or a tag write has it; whatever was opened and is no longer the next one is let go of. The queue is never changed here: at the end of the queue the repeat mode is left to the end of the file.
    private Task Preload()
    {
        return Preload(true);
    }

    // prepare is false for a file that was just written: it is already prepared, and the tag service that is reloading it still holds the gate that preparing would wait for.
    private async Task Preload(bool prepare)
    {
        await _preloadGate.WaitAsync();
        try
        {
            await SendCrossfade();

            int version;
            bool loaded;
            lock (_lock)
            {
                loaded = _loaded;
                version = _version;
            }

            // Nothing follows a temporary song.
            QueueItem? next = loaded && !IsTemporary ? FirstPlayable() : null;
            string? path = next is null ? null : await storeFile.GetPath(next.MediaFileID);
            bool isBeingWritten;
            lock (_lock)
            {
                // The reload after a write is the one that may open the file again, and it frees it.
                isBeingWritten = next is not null && _preloadReleasedMediaFileID == next.MediaFileID && prepare;
                if (next is not null && !prepare && _preloadReleasedMediaFileID == next.MediaFileID) _preloadReleasedMediaFileID = null;
            }

            if (next is null || path is null || isBeingWritten)
            {
                await ClearPreload();
                return;
            }

            double volume = await OutputVolume(next.MediaFileID, await ResolveVolume());
            lock (_lock)
            {
                if (_preloadedItemID == next.ItemID && Math.Abs(_preloadedVolume - volume) < 0.0001) return;
            }

            // Its tags are written before it is opened, as they are before a file plays: nothing swaps it under the player afterwards.
            // A file that is the current one or is already open ahead was prepared when it got there: preparing it again would swap a copy over a file that is open.
            bool isOpen;
            lock (_lock) isOpen = _preloadedMediaFileID == next.MediaFileID || Current?.MediaFileID == next.MediaFileID;

            if (prepare && !isOpen && PrepareFile is { } prepareFile)
            {
                try
                {
                    await prepareFile(next.MediaFileID);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogWarning("A file could not be prepared before it was opened ahead ({ExceptionType}).", exception.GetType().Name);
                }
            }

            lock (_lock)
            {
                if (version != _version || !_loaded) return;

                // A tag write took the file while it was being prepared: it is opened again by the reload after the write.
                if (prepare && _preloadReleasedMediaFileID == next.MediaFileID) return;

                _preloadedItemID = next.ItemID;
                _preloadedMediaFileID = next.MediaFileID;
                _preloadedVolume = volume;
            }

            serviceFileUse.UseNext(next.MediaFileID);
            await playerAudio.PreloadNext(path, volume);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nothing opened ahead only costs the gap: the file plays when it is its turn.
            logger.LogWarning("The next file could not be opened ahead ({ExceptionType}).", exception.GetType().Name);
        }
        finally
        {
            _preloadGate.Release();
        }
    }

    private async Task SendCrossfade()
    {
        TimeSpan length = TimeSpan.FromSeconds(await serviceSetting.GetCrossfadeSeconds());
        lock (_lock)
        {
            if (_crossfadeSent == length) return;

            _crossfadeSent = length;
        }

        await playerAudio.SetCrossfade(length);
    }

    private async Task ClearPreload()
    {
        lock (_lock)
        {
            _preloadedItemID = null;
            _preloadedMediaFileID = null;
        }

        await playerAudio.ClearNext();
        serviceFileUse.UseNext(null);
    }

    // The audio player let go of the file that was opened ahead (it stopped, or loaded another file): what this service remembers of it goes too.
    private void ForgetPreload()
    {
        lock (_lock)
        {
            _preloadedItemID = null;
            _preloadedMediaFileID = null;
        }

        serviceFileUse.UseNext(null);
    }

    // The audio player went on to the file it had opened ahead, by itself: the queue goes on to that item, which is not loaded again.
    private async Task OnAdvanced()
    {
        Guid itemID;
        int version;
        lock (_lock)
        {
            if (!_loaded || _preloadedItemID is not { } id) return;

            itemID = id;
            _preloadedItemID = null;
            _preloadedMediaFileID = null;
            version = BeginNewPlay();
        }

        ResponseQueue queue = serviceQueue.GetSnapshot();
        QueueItem? item = queue.UserQueueList.Concat(queue.SourceList).FirstOrDefault(x => x.ItemID == itemID);

        // The item left the queue after the player had gone on to it: the usual change to the next item takes over.
        if (item is null)
        {
            serviceFileUse.UseNext(null);
            await OnEnded();
            return;
        }

        await serviceQueue.Apply(new() { Edit = QueueEditEnum.Advance, Item = item });
        await serviceFileUse.Use(item.MediaFileID);
        serviceFileUse.UseNext(null);

        lock (_lock)
        {
            if (version != _version) return;

            _loaded = true;
            _loadedMediaFileID = item.MediaFileID;
            _loadedVersion = version;
            _isPlayRequested = true;
        }

        await playerAudio.SetVolume(await OutputVolume(item.MediaFileID, await ResolveVolume()));
        _changed?.Invoke();

        await Prefetch();
        await Preload();
    }

    #endregion -- Opening the next file ahead --

    public Func<Guid, Task>? PrepareFile { get; set; }

    public async Task<TimeSpan?> ReleaseForWrite(Guid mediaFileID)
    {
        if (Current?.MediaFileID != mediaFileID)
        {
            // The file the player has open ahead is let go of for the write, and opened again when it is done (ReloadAfterWrite). Nothing is playing from it, so there is no position to return to.
            bool isAhead;
            lock (_lock)
            {
                isAhead = _preloadedMediaFileID == mediaFileID;
                if (isAhead) _preloadReleasedMediaFileID = mediaFileID;
            }

            if (!isAhead) return null;

            await ClearPreload();

            return TimeSpan.Zero;
        }

        TimeSpan position;
        lock (_lock)
        {
            // Decided together with Resume's check, under one lock: a file that plays or is starting is not let go of.
            if (!_loaded || _isPlayRequested || playerAudio.IsPlaying || _loadedVersion != _version) return null;

            position = playerAudio.Position;
            _loaded = false;
            _isReleased = true;
            _playAfterReload = false;
            _releasedVersion = _version;
            _heldPosition = position;
        }

        await playerAudio.Stop();
        ForgetPreload();
        await serviceFileUse.Use(null);
        _changed?.Invoke();

        return position;
    }

    public async Task ReloadAfterWrite(Guid mediaFileID, TimeSpan position)
    {
        bool isAhead;
        lock (_lock)
        {
            isAhead = _preloadReleasedMediaFileID == mediaFileID;
        }

        // The file that was let go of was only open ahead: it is opened ahead again, in the background. The tag service that is calling still holds its own gate, which a preload in progress may be waiting for, so this does not wait for the preload.
        if (isAhead)
        {
            Fire(() => Preload(false));
            return;
        }

        int version;
        bool play;
        lock (_lock)
        {
            // Anything that started since the release (a play, a next, a clear) has taken over.
            if (_loaded || !_isReleased || _version != _releasedVersion || Current?.MediaFileID != mediaFileID) return;

            play = _playAfterReload;
            version = BeginNewPlay();
            _heldPosition = position;
        }

        // Its tags were just written (or the write failed): it is not prepared a second time.
        await StartCurrent(version, play, prepare: false);

        bool isReloaded;
        lock (_lock) isReloaded = _loaded && version == _version;
        if (isReloaded) await playerAudio.Seek(position);

        lock (_lock)
        {
            if (version == _version) _heldPosition = null;
        }

        _changed?.Invoke();
    }

    private async Task StopPlayback()
    {
        await playerAudio.Stop();
        ForgetPreload();
        lock (_lock)
        {
            _loaded = false;
            _isPlayRequested = false;
        }

        await serviceFileUse.Use(null);
        _changed?.Invoke();
    }

    private async Task RefreshStates()
    {
        List<FileState> stateList = await storeMetadata.GetFileStateList();
        lock (_lock)
        {
            _stateMap.Clear();
            foreach (FileState state in stateList) _stateMap[state.MediaFileID] = state.State;
        }

        _changed?.Invoke();
    }

    private async Task RefreshModes()
    {
        ShuffleModeEnum shuffle = await serviceSetting.GetShuffle();
        RepeatModeEnum repeat = await serviceSetting.GetRepeat();

        bool changed = false;
        lock (_lock)
        {
            // A mode the server has not heard of yet is the user's and stays as it is.
            if (!_shufflePending.IsPending)
            {
                changed |= shuffle != _shuffle;
                _shuffle = shuffle;
            }

            if (!_repeatPending.IsPending)
            {
                changed |= repeat != _repeat;
                _repeat = repeat;
            }
        }

        if (changed) _changed?.Invoke();
    }

    #endregion -- Playing the current item --

    #region -- Events --

    // The audio player says the file played to its end: the next playable item starts, or at the end of the queue the last one goes to history and everything stops and the file is released.
    private async Task OnEnded()
    {
        bool isTemporary;
        lock (_lock)
        {
            if (!_loaded) return;

            isTemporary = _temporaryItem is not null;
            if (isTemporary) _isPlayRequested = false;
        }

        // A temporary song just stops at its end; the queue does not go on.
        if (isTemporary)
        {
            _changed?.Invoke();
            return;
        }

        QueueItem? next = await FindNext();

        int version;
        lock (_lock)
        {
            if (!_loaded) return;

            version = BeginNewPlay();
        }

        if (next is null)
        {
            await serviceQueue.Apply(new() { Edit = QueueEditEnum.Advance });
            await StopPlayback();
            return;
        }

        await serviceQueue.Apply(new() { Edit = QueueEditEnum.Advance, Item = next });
        await StartCurrent(version);
    }

    // The audio player could not decode the file: the item is marked failed (its verified file stays) and the next one plays.
    private async Task OnFailed()
    {
        if (Current is not { } item) return;

        int version;
        bool isTemporary;
        lock (_lock)
        {
            _failedSet.Add(item.ItemID);
            version = BeginNewPlay();
            isTemporary = _temporaryItem is not null;
        }

        // A temporary song that cannot be decoded just stops.
        if (isTemporary)
        {
            await StopPlayback();
            return;
        }

        QueueItem? next = FirstPlayable();
        if (next is null)
        {
            await StopPlayback();
            return;
        }

        await serviceQueue.Apply(new() { Edit = QueueEditEnum.Advance, Item = next });
        await StartCurrent(version);
    }

    // The queue removed the item that was playing (a controller removed it): skip at once. It never enters history. What comes next is loaded and plays only if something was playing; a paused player stays paused.
    private async Task OnCurrentRemoved()
    {
        // The queue's current item is only loaded again when the temporary song ends.
        if (IsTemporary) return;

        bool wasPlaying = playerAudio.IsPlaying;
        int version;
        lock (_lock) version = BeginNewPlay();

        QueueItem? next = await FindNext();
        if (next is null)
        {
            await StopPlayback();
            return;
        }

        await serviceQueue.Apply(new() { Edit = QueueEditEnum.Advance, Item = next });
        await StartCurrent(version, wasPlaying);
    }

    private void EnsureWired()
    {
        lock (_lock)
        {
            if (_wired) return;

            _wired = true;
        }

        playerAudio.Ended += () => Fire(OnEnded);
        playerAudio.Advanced += () => Fire(OnAdvanced);
        playerAudio.Failed += _ =>
        {
            // Not the reason text: it is the platform's and not ours to log blindly. The synchronous part tells a load in progress that it failed.
            lock (_lock) _loadFailed = true;
            logger.LogWarning("The audio player could not play a file.");
            Fire(OnFailed);
        };
        playerAudio.Changed += () => _changed?.Invoke();
        playerAudio.OutputLost += () =>
        {
            lock (_lock)
            {
                _isPlayRequested = false;
                _playAfterReload = false;
                _silencedVersion = _version;
            }

            _changed?.Invoke();
        };
        serviceDownload.Changed += () => Fire(RefreshStates);
        serviceDownload.Changed += () => Fire(Preload);
        serviceSync.LibraryDiffApplied += _ => Fire(RefreshStates);
        serviceSync.Changed += () => Fire(RefreshModes);
        serviceSetting.Changed += () => Fire(RefreshModes);
        serviceSetting.Changed += () => Fire(Preload);
        serviceQueue.Changed += () =>
        {
            _changed?.Invoke();
            Fire(RefreshModes);
            Fire(Preload);
        };
        serviceQueue.CurrentRemoved += () => Fire(OnCurrentRemoved);
    }

    private void Fire(Func<Task> work)
    {
        _ = Guard(work);
    }

    private async Task Guard(Func<Task> work)
    {
        try
        {
            await Task.Run(work);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The player ended a background step with an error.");
        }
    }

    #endregion -- Events --
}
