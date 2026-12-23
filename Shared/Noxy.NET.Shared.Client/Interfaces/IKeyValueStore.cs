namespace Noxy.NET.Shared.Client;

// The app's preferences.
public interface IKeyValueStore
{
    string? Get(string key);

    void Set(string key, string value);

    void Remove(string key);
}
