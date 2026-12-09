using Android.App;
using Android.Runtime;
using Noxy.NET.MediaPlayer.AndroidApp.Services;

namespace Noxy.NET.MediaPlayer.AndroidApp;

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership)
    {
        // First thing in the process, so a crash while the app starts is written too.
        new CrashLog(FileSystem.AppDataDirectory).Install();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
