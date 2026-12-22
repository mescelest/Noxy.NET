using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Presentation.Services;

// A session that is made only when something is first done over it.
public class LazyRemoteSession(Lazy<IRemoteSession> session) : IRemoteSession
{
    public Task<int> Run(string command, Action<LogLine> onLine, CancellationToken token) => session.Value.Run(command, onLine, token);

    public Task UploadFolder(string localFolder, string remoteFolder, Action<string> say, CancellationToken token) => session.Value.UploadFolder(localFolder, remoteFolder, say, token);

    public Task UploadFile(string localFile, string remoteFile, Action<string> say, CancellationToken token) => session.Value.UploadFile(localFile, remoteFile, say, token);

    public Task DownloadMatching(string remoteFolder, string namePrefix, string localFolder, CancellationToken token) =>
        session.Value.DownloadMatching(remoteFolder, namePrefix, localFolder, token);
}
