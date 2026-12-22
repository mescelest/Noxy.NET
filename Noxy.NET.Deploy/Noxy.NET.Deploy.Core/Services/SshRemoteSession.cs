using System.Net.Sockets;
using System.Text;
using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;
using Renci.SshNet;
using Renci.SshNet.Common;
using Renci.SshNet.Sftp;

namespace Noxy.NET.Deploy.Services;

// The server over SSH. Commands run in a pty shell, as `ssh -t` did, so sudo can ask for its password the way it always does: the prompt is read from the output and
// answered from the SudoPasswordSession. Uploads and downloads go over SFTP.
// Not covered by unit tests (it needs a server): checked by hand, see the plan.
public sealed class SshRemoteSession(
    ServerSettings server,
    string keyFile,
    string? savedHostKey,
    Func<string, Task> saveHostKey,
    SudoPasswordSession sudo,
    IPrompts prompts,
    SecretMasker masker) : IRemoteSession, IDisposable
{
    private const int Port = 22;
    private const string MessageReplaced = "The connection was closed because the address, the user or the key changed. Run it again.";
    private static readonly TimeSpan PollDelay = TimeSpan.FromMilliseconds(25);
    private static readonly TimeSpan InterruptWait = TimeSpan.FromSeconds(3);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private SshClient? _ssh;
    private SftpClient? _sftp;
    private string? _savedKey = savedHostKey;
    private string? _hostKeyProblem;

    public void Dispose()
    {
        _sftp?.Dispose();
        _ssh?.Dispose();
        _gate.Dispose();
    }

    public async Task<int> Run(string command, Action<LogLine> onLine, CancellationToken token)
    {
        try
        {
            await _gate.WaitAsync(token);
        }
        catch (ObjectDisposedException)
        {
            throw new DeployStepException(MessageReplaced);
        }

        try
        {
            await EnsureConnected(token);
            return await RunInShell(command, onLine, token);
        }
        catch (ObjectDisposedException)
        {
            // The workspace made a new session while this one was busy: its settings changed.
            throw new DeployStepException(MessageReplaced);
        }
        catch (Exception e) when (e is SshException or InvalidOperationException)
        {
            Drop();
            throw new DeployStepException($"The connection to the server failed: {masker.Mask(e.Message)}");
        }
        finally
        {
            ReleaseGate();
        }
    }

    // The session may be disposed while a command still runs on it: there is nothing left to release then.
    private void ReleaseGate()
    {
        try
        {
            _gate.Release();
        }
        catch (ObjectDisposedException)
        {
            // Disposed with the session.
        }
    }

    public async Task UploadFolder(string localFolder, string remoteFolder, Action<string> say, CancellationToken token)
    {
        SftpClient sftp = await EnsureSftp(token);
        await Task.Run(() =>
        {
            List<FileInfo> fileList = [.. new DirectoryInfo(localFolder).EnumerateFiles("*", SearchOption.AllDirectories)];
            long total = Math.Max(1, fileList.Sum(x => x.Length));
            long sent = 0;
            EnsureRemoteFolder(sftp, remoteFolder);
            foreach ((int index, FileInfo file) in fileList.Index())
            {
                token.ThrowIfCancellationRequested();
                string relative = Path.GetRelativePath(localFolder, file.FullName).Replace('\\', '/');
                string remote = remoteFolder.TrimEnd('/') + "/" + relative;
                EnsureRemoteFolder(sftp, remote[..remote.LastIndexOf('/')]);
                // Named before it goes, so the line of a big file is there while it takes its time.
                say($"{sent * 100 / total}% · {index + 1}/{fileList.Count} · {relative}");
                Upload(sftp, file.FullName, remote, null);
                sent += file.Length;
            }
        }, token);
    }

    public async Task UploadFile(string localFile, string remoteFile, Action<string> say, CancellationToken token)
    {
        SftpClient sftp = await EnsureSftp(token);
        await Task.Run(() => Upload(sftp, localFile, remoteFile, new(new FileInfo(localFile).Length, say)), token);
    }

    private static void Upload(SftpClient sftp, string localFile, string remoteFile, UploadProgress? progress)
    {
        using FileStream stream = File.OpenRead(localFile);
        long length = stream.Length;
        sftp.UploadFile(stream, remoteFile, true, sent => progress?.Report((long)sent));
        progress?.Report(length);
    }

    public async Task DownloadMatching(string remoteFolder, string namePrefix, string localFolder, CancellationToken token)
    {
        SftpClient sftp = await EnsureSftp(token);
        await Task.Run(() =>
        {
            Directory.CreateDirectory(localFolder);
            foreach (ISftpFile entry in sftp.ListDirectory(remoteFolder))
            {
                token.ThrowIfCancellationRequested();
                if (entry.IsDirectory || !entry.Name.StartsWith(namePrefix, StringComparison.Ordinal)) continue;
                using FileStream stream = File.Create(Path.Combine(localFolder, entry.Name));
                sftp.DownloadFile(entry.FullName, stream);
            }
        }, token);
    }

    private async Task<int> RunInShell(string command, Action<LogLine> onLine, CancellationToken token)
    {
        string sentinel = "__NOXY_" + Guid.NewGuid().ToString("N") + "_";
        PtyOutputParser parser = new(sentinel);
        using ShellStream stream = _ssh!.CreateShellStream("xterm", 200, 40, 0, 0, 4096);

        try
        {
            // The first output is the banner and the prompt of the login shell: no echo, no prompt, and a marker to know when the shell is ready.
            stream.WriteLine("stty -echo 2>/dev/null; PS1=; PS2=; echo \"NOXYREADY_$$\"");
            await ReadUntilReady(stream, token);

            stream.WriteLine($"{command}; echo {sentinel}$?");
            while (true)
            {
                if (!stream.DataAvailable)
                {
                    await Task.Delay(PollDelay, token);
                    continue;
                }

                foreach (ParsedItem item in parser.Feed(stream.Read()))
                {
                    switch (item.Kind)
                    {
                        case ParsedKindEnum.Line:
                            onLine(new(masker.Mask(item.Text), LogLevelEnum.Info));
                            break;
                        case ParsedKindEnum.SudoPrompt:
                            stream.WriteLine(await sudo.PasswordFor(false, token));
                            break;
                        case ParsedKindEnum.WrongPassword:
                            stream.Write("\x03");
                            await sudo.PasswordFor(true, token);
                            break;
                        case ParsedKindEnum.Exit:
                            return item.ExitCode;
                        default:
                            throw new InvalidOperationException($"Unknown kind {item.Kind}.");
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Ctrl-C ends what the command is doing; the shell goes away with the stream.
            stream.Write("\x03");
            await Task.Delay(InterruptWait, CancellationToken.None);
            throw;
        }
    }

    private static async Task ReadUntilReady(ShellStream stream, CancellationToken token)
    {
        StringBuilder seen = new();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (!stream.DataAvailable)
            {
                await Task.Delay(PollDelay, token);
                continue;
            }

            seen.Append(stream.Read());
            if (PtyOutputParser.IsReady(seen.ToString())) return;
        }
    }

    private async Task EnsureConnected(CancellationToken token)
    {
        if (_ssh is { IsConnected: true }) return;
        Drop();

        if (File.Exists(keyFile))
        {
            try
            {
                PrivateKeyFile key = new(keyFile);
                _ssh = await Connect(new(server.Address, Port, server.User, new PrivateKeyAuthenticationMethod(server.User, key)), token);
                return;
            }
            catch (SshAuthenticationException)
            {
                // The server does not know this key (or it has a passphrase): the password it is.
            }
            catch (SshException e) when (e is not SshConnectionException)
            {
                // A key file that cannot be read: the same.
            }
        }

        string? password = await prompts.AskPassword(PasswordReasonEnum.Login, token);
        if (string.IsNullOrEmpty(password)) throw new DeployStepException("No password was given.");
        masker.Add(password);
        _ssh = await Connect(new(server.Address, Port, server.User, new PasswordAuthenticationMethod(server.User, password)), token);
    }

    private async Task<SshClient> Connect(ConnectionInfo info, CancellationToken token)
    {
        SshClient client = new(info);
        client.HostKeyReceived += HostKeyHandler;
        try
        {
            await Task.Run(client.Connect, token);
        }
        catch (Exception) when (_hostKeyProblem is not null)
        {
            client.Dispose();
            throw new DeployStepException(_hostKeyProblem);
        }
        catch (SshAuthenticationException)
        {
            client.Dispose();
            throw;
        }
        catch (Exception e) when (e is SshException or SocketException)
        {
            client.Dispose();
            throw new DeployStepException($"Could not connect to {server.Target}: {e.Message}");
        }

        return client;
    }

    private async Task<SftpClient> EnsureSftp(CancellationToken token)
    {
        await EnsureConnected(token);
        if (_sftp is { IsConnected: true }) return _sftp;

        SftpClient sftp = new(_ssh!.ConnectionInfo);
        sftp.HostKeyReceived += HostKeyHandler;
        await Task.Run(sftp.Connect, token);
        _sftp = sftp;
        return sftp;
    }

    private void HostKeyHandler(object? sender, HostKeyEventArgs e)
    {
        string offered = "SHA256:" + e.FingerPrintSHA256;
        switch (HostKeyPolicy.Check(_savedKey, offered))
        {
            case HostKeyDecisionEnum.Trust:
                e.CanTrust = true;
                break;
            case HostKeyDecisionEnum.AskUser:
                // This runs on the connecting thread, which waits for the dialog; the dialog does not need it.
                e.CanTrust = prompts.ConfirmHostKey(offered).GetAwaiter().GetResult();
                if (e.CanTrust)
                {
                    saveHostKey(offered).GetAwaiter().GetResult();
                    _savedKey = offered;
                }
                else
                {
                    _hostKeyProblem = "The server's host key was not trusted, so nothing was sent.";
                }

                break;
            case HostKeyDecisionEnum.Reject:
                e.CanTrust = false;
                _hostKeyProblem = $"The server's host key changed (saved {_savedKey}, now {offered}). Nothing was sent. If you reinstalled the server, forget the host key in Settings.";
                break;
            default:
                throw new InvalidOperationException("Unknown host key decision.");
        }
    }

    private static void EnsureRemoteFolder(SftpClient sftp, string path)
    {
        string current = path.StartsWith('/') ? "" : ".";
        foreach (string part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            current += "/" + part;
            if (!sftp.Exists(current)) sftp.CreateDirectory(current);
        }
    }

    private void Drop()
    {
        _sftp?.Dispose();
        _ssh?.Dispose();
        _sftp = null;
        _ssh = null;
    }
}
