using Noxy.NET.Shared.Client;

namespace Noxy.NET.Accounts.WindowsApp.Services;

public class PreferencesStore : IKeyValueStore
{
    public string? Get(string key)
    {
        string value = Preferences.Default.Get(key, string.Empty);

        return string.IsNullOrEmpty(value) ? null : value;
    }

    public void Set(string key, string value) => Preferences.Default.Set(key, value);

    public void Remove(string key) => Preferences.Default.Remove(key);
}
