using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface IUploadService
{
    // Raised when a call to Upload begins sending, with the number of files.
    event Action<int>? Started;

    // Raised once every file of a call to Upload has a final answer. Can come long after Upload returned: the server finishes each file in the background and tells the app on the hub.
    event Action<UploadBatchResult>? BatchCompleted;

    // Where the files that are being uploaded stand; null when nothing is. Counts every call to Upload that has not finished yet, and is cleared once each of their files has a final answer.
    UploadProgress? Progress { get; }

    // Raised whenever Progress changes: a file got its answer, more files were added, or the wait for the server began or ended.
    event Action? ProgressChanged;

    // Stops what has not been stored yet, in every upload that is going on: the file being sent is aborted, files still waiting are not sent, and a wait for the server ends. Each of those counts as cancelled in its batch. Files the server has already accepted are not taken back. Does nothing when nothing is uploading.
    void Cancel();

    // Sends the files one after the other, in the order given, to the library. With a playlist ID each file that the server accepts into the library is also added to that playlist, once the server says it is stored. A file the server refuses is part of the result and never throws. The result of a file that is accepted but never reported (the hub is down) is not part of any batch, so such a batch does not complete.
    Task Upload(List<UploadFile> fileList, Guid? playlistID = null);
}
