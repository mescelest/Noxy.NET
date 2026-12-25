// ReSharper disable once CheckNamespace

namespace Noxy.NET.Accounts.WindowsApp.WinUI;

public partial class App
{
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
