namespace Noxy.NET.PoE2ItemFilter.WindowsApp;

public partial class App
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new(new MainPage()) { Title = AppConstants.AppName, MinimumWidth = AppConstants.WindowMinimumWidth };
    }
}
