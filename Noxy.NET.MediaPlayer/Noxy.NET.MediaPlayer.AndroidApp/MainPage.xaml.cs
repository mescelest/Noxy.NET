using WebView = Android.Webkit.WebView;

namespace Noxy.NET.MediaPlayer.AndroidApp;

public partial class MainPage
{
    private WebView? _webView;

    public MainPage()
    {
        InitializeComponent();
        WebViewHost.BlazorWebViewInitialized += (_, args) => _webView = args.WebView;
    }

    // A web view goes on animating with the screen off unless it is told to stop. Scripts still run while it is paused.
    public void PauseDrawing()
    {
        _webView?.OnPause();
    }

    public void ResumeDrawing()
    {
        _webView?.OnResume();
    }
}
