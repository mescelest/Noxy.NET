using System.ComponentModel;
using System.Net;
using System.Threading.Channels;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Domain.Responses.Playlist;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public sealed class UploadService : IUploadService, IDisposable
{
    private sealed class Batch(Guid? playlistID, int total)
    {
        public Guid? PlaylistID { get; } = playlistID;
        public int Remaining { get; set; } = total;
        public int SucceededCount { get; set; }
        public int DuplicateCount { get; set; }
        public int ExistingAddedCount { get; set; }
        public int CancelledCount { get; set; }
        public List<UploadFailure> FailureList { get; } = [];
    }

    private readonly IApiClient _clientApi;
    private readonly ISyncService _serviceSync;
    private readonly IMetadataStore _storeMetadata;
    private readonly IDelay _delay;
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Batch> _jobMap = [];

    // A result can arrive before the answer to the request that started the job: it waits here until the job is known.
    private readonly Dictionary<Guid, ResponseUploadResult> _earlyMap = [];
    private int _activeCount;

    // One for every call to Upload that is still going on, so Cancel can reach them all.
    private readonly List<CancellationTokenSource> _cancelSourceList = [];

    // The progress of every upload that is not finished, guarded by _lock. All zero when nothing is being uploaded.
    private int _totalCount;
    private int _doneCount;
    private int _failedCount;
    private DateTime? _waitingUntil;

    private const int BufferSize = 81920;

    // The server limits how many files are accepted in a while and says how long to wait (Retry-After). A file it turned away for that is sent again after the wait, this many times at most.
    private const int MaxRateLimitRetryCount = 3;
    private static readonly TimeSpan DefaultRetryAfter = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan MinRetryAfter = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromMinutes(5);

    public event Action<int>? Started;

    public event Action<UploadBatchResult>? BatchCompleted;

    public event Action? ProgressChanged;

    public UploadProgress? Progress
    {
        get
        {
            lock (_lock) return _totalCount == 0 ? null : new(_totalCount, _doneCount, _failedCount, _waitingUntil);
        }
    }

    public UploadService(IApiClient clientApi, ISyncService serviceSync, IMetadataStore storeMetadata, IDelay delay)
    {
        _clientApi = clientApi;
        _serviceSync = serviceSync;
        _storeMetadata = storeMetadata;
        _delay = delay;
        _serviceSync.UploadResultReceived += OnUploadResultReceived;
    }

    public async Task Upload(List<UploadFile> fileList, Guid? playlistID = null)
    {
        if (fileList.Count == 0) return;

        Batch batch = new(playlistID, fileList.Count);
        using CancellationTokenSource cancelSource = new();
        CancellationToken cancellationToken = cancelSource.Token;
        Started?.Invoke(fileList.Count);
        lock (_lock)
        {
            _activeCount++;
            _totalCount += fileList.Count;
            _cancelSourceList.Add(cancelSource);
        }

        ProgressChanged?.Invoke();

        string folder = Path.Combine(Path.GetTempPath(), $"{PresentationConstants.UploadStagingFolderPrefix}{Guid.CreateVersion7()}");
        Channel<UploadFile> stagedChannel = Channel.CreateUnbounded<UploadFile>();
        Task staging = Stage(batch, fileList, folder, stagedChannel.Writer, cancellationToken);
        try
        {
            // The picked files are read into the folder one after the other, and each is sent as soon as it is there, in the order given: the first goes out while the rest are still being read. A picked file can only be read while the page that offered it is still there, so a file the page lost before its turn is a failure of its own.
            await foreach (UploadFile file in stagedChannel.Reader.ReadAllAsync())
            {
                // A file that was read before the cancel is not sent.
                if (cancellationToken.IsCancellationRequested) Finish(batch, UploadOutcomeEnum.Cancelled, null);
                else await Send(batch, file, cancellationToken);
            }
        }
        finally
        {
            await staging;
            DeleteFolder(folder);

            lock (_lock)
            {
                _activeCount--;
                _cancelSourceList.Remove(cancelSource);

                // Every job of this call is known by now, so a result still waiting here belongs to another device's upload.
                if (_activeCount == 0) _earlyMap.Clear();
            }
        }
    }

    public void Cancel()
    {
        List<CancellationTokenSource> sourceList;
        lock (_lock) sourceList = [.. _cancelSourceList];

        foreach (CancellationTokenSource source in sourceList)
        {
            // A call to Upload that ended in the meantime disposed its source.
            try
            {
                source.Cancel();
            }
            catch (ObjectDisposedException) { }
        }
    }

    public void Dispose()
    {
        _serviceSync.UploadResultReceived -= OnUploadResultReceived;
    }

    // Copies each picked file into the folder and hands the files, as they are read from there, to the writer, in the order given. A file that cannot be read is a failure of its own and does not stop the others. A cancel stops the reading: the files not read yet count as cancelled. The writer is completed when the last file is done.
    private async Task Stage(Batch batch, List<UploadFile> fileList, string folder, ChannelWriter<UploadFile> writer, CancellationToken cancellationToken)
    {
        try
        {
            foreach (UploadFile file in fileList)
            {
                // Lets the sending of the file before this one go on between two reads.
                await Task.Yield();

                if (cancellationToken.IsCancellationRequested)
                {
                    Finish(batch, UploadOutcomeEnum.Cancelled, null);
                    continue;
                }

                string path = Path.Combine(folder, Guid.CreateVersion7().ToString());
                try
                {
                    Directory.CreateDirectory(folder);
                    await using Stream source = file.OpenContent();
                    await using FileStream target = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, true);
                    await source.CopyToAsync(target, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    Finish(batch, UploadOutcomeEnum.Cancelled, null);
                    continue;
                }
                catch (Exception)
                {
                    Finish(batch, UploadOutcomeEnum.Failed, new(file.Name, PresentationTexts.ActionMessageUploadFailed));
                    continue;
                }

                await writer.WriteAsync(file with { OpenContent = () => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, true) });
            }
        }
        finally
        {
            writer.Complete();
        }
    }

    // A temporary folder that cannot be removed now is left to the system.
    private static void DeleteFolder(string folder)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }

    private async Task Send(Batch batch, UploadFile file, CancellationToken cancellationToken)
    {
        ResponseUploadAccepted? sent = await TrySend(batch, file, cancellationToken);
        if (sent is not { } accepted) return;

        ResponseUploadResult? early;
        lock (_lock)
        {
            if (!_earlyMap.Remove(accepted.JobID, out early))
            {
                _jobMap[accepted.JobID] = batch;
            }
        }

        if (early is not null) await Handle(batch, early);
    }

    // The answer to the file, or null when it failed or was cancelled (already counted in the batch). A file the server turned away because of its rate limit waits for the time the server named and is sent again. A cancel aborts the send and the wait.
    private async Task<ResponseUploadAccepted?> TrySend(Batch batch, UploadFile file, CancellationToken cancellationToken)
    {
        for (int attempt = 0;; attempt++)
        {
            TimeSpan? retryAfter;
            try
            {
                return await _clientApi.UploadMedia(file.Name, file.ContentType, file.OpenContent, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Finish(batch, UploadOutcomeEnum.Cancelled, null);
                return null;
            }
            catch (ApiException exception) when (exception.Status == HttpStatusCode.TooManyRequests && attempt < MaxRateLimitRetryCount)
            {
                retryAfter = exception.RetryAfter;
            }
            catch (Exception exception) when (exception is ApiException || exception.IsOfflineFailure)
            {
                Finish(batch, UploadOutcomeEnum.Failed, new(file.Name, exception.ToActionMessage(PresentationTexts.ActionMessageUploadFailed)));
                return null;
            }
            catch (Exception)
            {
                // Any other failure of one file is that file's own: the rest of the batch is still sent, and the batch still ends.
                Finish(batch, UploadOutcomeEnum.Failed, new(file.Name, PresentationTexts.ActionMessageUploadFailed));
                return null;
            }

            try
            {
                await WaitForServer(retryAfter, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                Finish(batch, UploadOutcomeEnum.Cancelled, null);
                return null;
            }
        }
    }

    private async Task WaitForServer(TimeSpan? retryAfter, CancellationToken cancellationToken)
    {
        TimeSpan wait = Clamp(retryAfter ?? DefaultRetryAfter, MinRetryAfter, MaxRetryAfter);
        lock (_lock) _waitingUntil = DateTime.UtcNow + wait;
        ProgressChanged?.Invoke();

        try
        {
            await _delay.Wait(wait, cancellationToken);
        }
        finally
        {
            lock (_lock) _waitingUntil = null;
            ProgressChanged?.Invoke();
        }
    }

    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max)
    {
        return value < min ? min : value > max ? max : value;
    }

    private void OnUploadResultReceived(ResponseUploadResult result)
    {
        Batch? batch;
        lock (_lock)
        {
            if (!_jobMap.Remove(result.JobID, out batch))
            {
                if (_activeCount > 0) _earlyMap[result.JobID] = result;

                return;
            }
        }

        _ = Handle(batch, result);
    }

    private async Task Handle(Batch batch, ResponseUploadResult result)
    {
        // A file the library already held is not a failure and is not stored again. Sent to a playlist it still goes into the playlist, by the rules of that playlist.
        bool isDuplicate = result.Reason == UploadFailureReasonEnum.Duplicate;

        if (!isDuplicate && (!result.Succeeded || result.Media is null))
        {
            Finish(batch, UploadOutcomeEnum.Failed, new(result.Title, ReasonMessageOf(result.Reason)));
            return;
        }

        if (batch.PlaylistID is not { } playlistID || result.Media is null)
        {
            Finish(batch, isDuplicate ? UploadOutcomeEnum.AlreadyInLibrary : UploadOutcomeEnum.Added, null);
            return;
        }

        if (isDuplicate && await PlaylistRefuses(playlistID, result.Media.ID))
        {
            Finish(batch, UploadOutcomeEnum.Failed, new(result.Title, PresentationTexts.UploadMessageAlreadyInPlaylist));
            return;
        }

        try
        {
            await _clientApi.AddPlaylistEntryList(playlistID, new() { MediaFileIDList = [result.Media.ID] });
        }
        catch (Exception exception) when (exception is ApiException || exception.IsOfflineFailure)
        {
            Finish(batch, UploadOutcomeEnum.Failed, new(result.Title, PresentationTexts.UploadMessageNotAddedToPlaylist));
            return;
        }

        Finish(batch, isDuplicate ? UploadOutcomeEnum.AlreadyInLibraryAddedToPlaylist : UploadOutcomeEnum.Added, null);
    }

    // A playlist that does not take duplicates keeps its one entry of a media file, and the server then adds nothing; the app has to tell the user. The answer comes from the playlist as the device has it.
    private async Task<bool> PlaylistRefuses(Guid playlistID, Guid mediaFileID)
    {
        ResponsePlaylistDetail? detail = await _storeMetadata.GetPlaylistDetail(playlistID);

        return detail is { AllowDuplicates: false } && detail.EntryList.Any(x => x.MediaFileID == mediaFileID);
    }

    // One file of the batch has its final answer. The batch is reported when the last one is in.
    private void Finish(Batch batch, UploadOutcomeEnum outcome, UploadFailure? failure)
    {
        UploadBatchResult? completed = null;
        lock (_lock)
        {
            switch (outcome)
            {
                case UploadOutcomeEnum.Added:
                    batch.SucceededCount++;
                    break;
                case UploadOutcomeEnum.AlreadyInLibrary:
                    batch.DuplicateCount++;
                    break;
                case UploadOutcomeEnum.AlreadyInLibraryAddedToPlaylist:
                    batch.DuplicateCount++;
                    batch.ExistingAddedCount++;
                    break;
                case UploadOutcomeEnum.Failed:
                    break;
                case UploadOutcomeEnum.Cancelled:
                    batch.CancelledCount++;
                    break;
                default:
                    throw new InvalidEnumArgumentException(nameof(outcome), (int)outcome, typeof(UploadOutcomeEnum));
            }

            if (failure is not null) batch.FailureList.Add(failure);

            batch.Remaining--;
            if (batch.Remaining == 0) completed = new(batch.PlaylistID, batch.SucceededCount, batch.DuplicateCount, batch.ExistingAddedCount, [.. batch.FailureList], batch.CancelledCount);

            _doneCount++;
            if (outcome == UploadOutcomeEnum.Failed) _failedCount++;

            // Every file of every upload has its answer: the next upload starts counting from zero.
            if (_doneCount >= _totalCount) _totalCount = _doneCount = _failedCount = 0;
        }

        ProgressChanged?.Invoke();
        if (completed is not null) BatchCompleted?.Invoke(completed);
    }

    private static string ReasonMessageOf(UploadFailureReasonEnum? reason)
    {
        return reason switch
        {
            null or UploadFailureReasonEnum.Unknown => PresentationTexts.UploadMessageUnknown,
            UploadFailureReasonEnum.LibraryFull => PresentationTexts.UploadMessageLibraryFull,
            UploadFailureReasonEnum.FileMissing => PresentationTexts.UploadMessageFileMissing,
            UploadFailureReasonEnum.Duplicate => PresentationTexts.UploadMessageDuplicate,
            _ => throw new InvalidEnumArgumentException(nameof(reason), (int)reason.Value, typeof(UploadFailureReasonEnum))
        };
    }
}
