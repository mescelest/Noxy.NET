using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Controls;
using Noxy.NET.Deploy.Presentation.Services;
using Window = Microsoft.UI.Xaml.Window;

namespace Noxy.NET.Deploy.WindowsApp;

// Closing the window while a run is going would leave the service stopped. It asks first; on yes it cancels the run, waits for the finally steps (the service is started again) and closes.
public class CloseGuard(Window window)
{
    private static readonly TimeSpan PollEvery = TimeSpan.FromMilliseconds(100);

    private bool _isConfirmed;

    public static void Attach(Window window)
    {
        CloseGuard guard = new(window);
        window.AppWindow.Closing += guard.ClosingHandler;
    }

    private async void ClosingHandler(AppWindow sender, AppWindowClosingEventArgs args)
    {
        RunService? service = IPlatformApplication.Current?.Services.GetService<RunService>();
        if (_isConfirmed || service is not { IsRunning: true }) return;

        args.Cancel = true;
        ContentDialog dialog = new()
        {
            XamlRoot = window.Content.XamlRoot,
            Title = AppTexts.CloseWhileRunningTitle,
            Content = AppTexts.CloseWhileRunningMessage,
            PrimaryButtonText = AppTexts.CloseAnyway,
            CloseButtonText = AppTexts.KeepOpen,
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        service.CancelAll();
        while (service.IsRunning) await Task.Delay(PollEvery);

        _isConfirmed = true;
        window.Close();
    }
}
