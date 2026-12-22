using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Interfaces;

// The server, over SSH. A command that starts with or contains sudo may ask for the password through the session.
public interface IRemoteSession
{
    // Runs the command to its end and gives its exit code, with the output lines streamed to onLine.
    Task<int> Run(string command, Action<LogLine> onLine, CancellationToken token);

    // The files of localFolder (not the folder itself) into remoteFolder. say gets how far it has come.
    Task UploadFolder(string localFolder, string remoteFolder, Action<string> say, CancellationToken token);

    Task UploadFile(string localFile, string remoteFile, Action<string> say, CancellationToken token);

    // Every file of remoteFolder whose name starts with namePrefix, into localFolder.
    Task DownloadMatching(string remoteFolder, string namePrefix, string localFolder, CancellationToken token);
}
