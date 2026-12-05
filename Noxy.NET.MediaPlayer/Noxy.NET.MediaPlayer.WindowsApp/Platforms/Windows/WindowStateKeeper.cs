using System.Runtime.InteropServices;
using Windows.Graphics;
using Microsoft.Extensions.Logging;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Window = Microsoft.UI.Xaml.Window;

// ReSharper disable once CheckNamespace
namespace Noxy.NET.MediaPlayer.WindowsApp.Services;

// Remembers where the window was, how big, and whether it was maximised, and puts it back at the next start. What is kept is a WindowPlacement in the preferences of the device. The rules for fitting it to the screens that are connected now are those of the placement itself.
public class WindowStateKeeper(IDevicePreferenceStorage storageDevicePreference, ILogger<WindowStateKeeper> logger)
{
    // A move or a resize is a stream of changes: the last one is kept once it has been quiet for this long.
    private const int SaveDelayMilliseconds = 500;
    private const double DefaultDpi = 96.0;

    private AppWindow? _appWindow;
    private DispatcherQueue? _dispatcher;
    private Timer? _saveTimer;

    // The bounds of the window while it is neither maximised nor minimised: what a maximised window goes back to.
    private RectInt32? _normalBounds;

    // Called once the window exists.
    public void Attach(Window window)
    {
        _appWindow = window.AppWindow;
        _dispatcher = window.DispatcherQueue;
        _saveTimer = new(_ => _dispatcher?.TryEnqueue(Save), null, Timeout.Infinite, Timeout.Infinite);

        Restore();

        _appWindow.Changed += OnChanged;
        window.Closed += (_, _) => Save();
    }

    private void Restore()
    {
        if (_appWindow is null) return;

        try
        {
            // The preferences of the platform answer at once: the task is already done.
            WindowPlacement? saved = WindowPlacement.Parse(storageDevicePreference.Get(PresentationConstants.WindowPlacementKey).GetAwaiter().GetResult());
            if (saved is null)
            {
                RememberBounds();
                return;
            }

            nint handle = Win32Interop.GetWindowFromWindowId(_appWindow.Id);
            int minimumWidth = (int)Math.Ceiling(PresentationConstants.WindowMinimumWidth * GetDpiForWindow(handle) / DefaultDpi);
            WindowPlacement placement = saved.FitTo(GetWorkAreaList(), minimumWidth);

            if (placement is { X: { } x, Y: { } y }) _appWindow.MoveAndResize(new(x, y, placement.Width, placement.Height));
            else _appWindow.Resize(new(placement.Width, placement.Height));

            RememberBounds();
            if (placement.IsMaximized && _appWindow.Presenter is OverlappedPresenter presenter) presenter.Maximize();
        }
        catch (Exception exception) when (exception is InvalidOperationException or COMException or ArgumentException or InvalidCastException)
        {
            // The window then opens where and as big as a new one: it is not worth stopping the app for.
            logger.LogWarning("The window could not be put back where it was ({ExceptionType}).", exception.GetType().Name);
        }
    }

    // The work area of every display (the screen without the taskbar), the main one first: a window that is on none of them goes there.
    private static List<ScreenRect> GetWorkAreaList()
    {
        DisplayArea primary = DisplayArea.Primary;
        List<ScreenRect> workAreaList = [ToScreenRect(primary.WorkArea)];

        // By index, not enumerated: enumerating this projected list failed with an InvalidCastException when the window opened.
        IReadOnlyList<DisplayArea> displayList = DisplayArea.FindAll();
        for (int i = 0; i < displayList.Count; i++)
        {
            DisplayArea display = displayList[i];
            if (display.DisplayId.Value != primary.DisplayId.Value) workAreaList.Add(ToScreenRect(display.WorkArea));
        }

        return workAreaList;
    }

    private static ScreenRect ToScreenRect(RectInt32 rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    private void OnChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (!args.DidSizeChange && !args.DidPositionChange && !args.DidPresenterChange) return;

        RememberBounds();
        _saveTimer?.Change(SaveDelayMilliseconds, Timeout.Infinite);
    }

    // Keeps the bounds of the window while it is a normal window: not maximised (the bounds are then the screen), not minimised (Windows puts it far off screen) and not full screen.
    private void RememberBounds()
    {
        if (_appWindow?.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Restored }) return;

        _normalBounds = new(_appWindow.Position.X, _appWindow.Position.Y, _appWindow.Size.Width, _appWindow.Size.Height);
    }

    private void Save()
    {
        if (_appWindow?.Presenter is not OverlappedPresenter presenter || _normalBounds is not { } bounds) return;

        // A minimised window has no place of its own: what was kept before stays.
        if (presenter.State == OverlappedPresenterState.Minimized) return;

        try
        {
            WindowPlacement placement = new(bounds.X, bounds.Y, bounds.Width, bounds.Height, presenter.State == OverlappedPresenterState.Maximized);
            storageDevicePreference.Set(PresentationConstants.WindowPlacementKey, placement.Serialize()).GetAwaiter().GetResult();
        }
        catch (Exception exception) when (exception is InvalidOperationException or COMException)
        {
            logger.LogWarning("The place of the window could not be kept ({ExceptionType}).", exception.GetType().Name);
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint handle);
}
