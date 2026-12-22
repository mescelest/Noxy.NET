namespace Noxy.NET.Deploy.Services;

// Says how far an upload has come, at each ten percent of it. An upload under a megabyte is over at once and says nothing.
public class UploadProgress(long total, Action<string> say)
{
    private const long Megabyte = 1024 * 1024;
    private const int Step = 10;

    private readonly Lock _lock = new();
    private int _said;

    // sent is what has gone of the whole upload. The SFTP callbacks come from the thread pool, so an older one may arrive late: it is ignored.
    public void Report(long sent)
    {
        if (total < Megabyte) return;

        lock (_lock)
        {
            int percent = (int)(Math.Min(sent, total) * 100 / total) / Step * Step;
            if (percent <= _said) return;

            _said = percent;
            say($"Uploaded {percent}% ({sent / Megabyte} of {total / Megabyte} MB)");
        }
    }
}
