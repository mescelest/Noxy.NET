using Noxy.NET.Shared.Windows;

namespace Noxy.NET.PoE2ItemFilter.WindowsApp.Services;

// Keeps the place of the window in the preferences of the app.
public class PreferenceWindowPlacementStorage : IWindowPlacementStorage
{
    public Task<string?> Get()
    {
        string? text = Preferences.Default.Get<string?>(AppConstants.WindowPlacementKey, null);

        return Task.FromResult(text);
    }

    public Task Set(string text)
    {
        Preferences.Default.Set(AppConstants.WindowPlacementKey, text);

        return Task.CompletedTask;
    }
}
