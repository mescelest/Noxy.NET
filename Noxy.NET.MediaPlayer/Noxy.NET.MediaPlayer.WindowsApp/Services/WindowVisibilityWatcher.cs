using System.Runtime;
using Microsoft.UI.Windowing;
using Noxy.NET.MediaPlayer.Presentation.Services;
using Window = Microsoft.UI.Xaml.Window;

namespace Noxy.NET.MediaPlayer.WindowsApp.Services;

// Tells AppVisibility when the window is out of sight (minimised or hidden), so what only serves the screen stops while the music goes on. A window that stays hidden also gets the memory of the app given back, as nobody is waiting for the short pause that takes.
public class WindowVisibilityWatcher(AppVisibility visibility)
{
    // The window must stay hidden this long before the memory is trimmed, so a quick minimise and restore costs nothing.
    private static readonly TimeSpan TrimDelay = TimeSpan.FromSeconds(30);

    private AppWindow? _appWindow;
    private CancellationTokenSource? _trimSource;

    // Called once the window exists.
    public void Attach(Window window)
    {
        _appWindow = window.AppWindow;
        _appWindow.Changed += OnChanged;
        window.VisibilityChanged += (_, _) => Update();
        Update();
    }

    private void OnChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (!args.DidVisibilityChange && !args.DidPresenterChange && !args.DidSizeChange && !args.DidPositionChange) return;

        Update();
    }

    private void Update()
    {
        if (_appWindow is null) return;

        bool isMinimised = _appWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized };
        if (_appWindow.IsVisible && !isMinimised) Show();
        else Hide();
    }

    private void Show()
    {
        CancelTrim();
        visibility.Show();
    }

    private void Hide()
    {
        // Already hidden: the trim that is waiting stays.
        if (!visibility.IsVisible) return;

        visibility.Hide();
        _trimSource = new();
        _ = Trim(_trimSource.Token);
    }

    private void CancelTrim()
    {
        _trimSource?.Cancel();
        _trimSource?.Dispose();
        _trimSource = null;
    }

    private static async Task Trim(CancellationToken token)
    {
        try
        {
            await Task.Delay(TrimDelay, token);
        }
        catch (OperationCanceledException)
        {
            // The window came back before the delay was over.
            return;
        }

        // The large object heap is compacted once as well: the big buffers of a render live there, and it is otherwise never moved.
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }
}
