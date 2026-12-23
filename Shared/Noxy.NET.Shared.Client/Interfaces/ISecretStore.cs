namespace Noxy.NET.Shared.Client;

// The platform's secure storage.
public interface ISecretStore
{
    Task<string?> Get(string key);

    Task Set(string key, string value);

    void Remove(string key);
}
