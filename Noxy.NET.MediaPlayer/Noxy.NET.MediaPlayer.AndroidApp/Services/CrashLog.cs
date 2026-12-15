using System.Globalization;
using System.Text;
using Android.Runtime;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// Writes what ends the app to a file, so a crash that happens while nobody is connected can still be read afterwards. It is the app's last word: nothing in here may throw.
public class CrashLog
{
    // The file is started again past this size, so it never grows without end.
    private const long MaxBytes = 512 * 1024;
    private const string FileName = "crash.log";

    private readonly Lock _lock = new();
    private readonly string _path;

    public CrashLog(string directory)
    {
        _path = Path.Combine(directory, FileName);
    }

    // Listens to the three places an exception can end the app from: a managed thread, a task nobody awaited, and a callback that came in from Java.
    public void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Write("AppDomain.UnhandledException", args.ExceptionObject as Exception, args.IsTerminating);
        TaskScheduler.UnobservedTaskException += (_, args) => Write("TaskScheduler.UnobservedTaskException", args.Exception, false);
        AndroidEnvironment.UnhandledExceptionRaiser += (_, args) => Write("AndroidEnvironment.UnhandledExceptionRaiser", args.Exception, true);
    }

    private void Write(string source, Exception? exception, bool isTerminating)
    {
        try
        {
            StringBuilder text = new();
            text.AppendLine(CultureInfo.InvariantCulture,
                $"=== {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {source} (terminating: {isTerminating}) thread {Environment.CurrentManagedThreadId} \"{Thread.CurrentThread.Name}\" pool: {Thread.CurrentThread.IsThreadPoolThread}");
            text.AppendLine(exception?.ToString() ?? "No exception object.");
            text.AppendLine();

            lock (_lock)
            {
                if (File.Exists(_path) && new FileInfo(_path).Length > MaxBytes) File.Delete(_path);

                File.AppendAllText(_path, text.ToString());
            }
        }
        catch
        {
            // Nothing is left to report this to.
        }
    }
}
