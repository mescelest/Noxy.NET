using Noxy.NET.Shared.Client;

namespace Noxy.NET.IdleGame.WindowsApp.Services;

public class SecureStore : ISecretStore
{
    public Task<string?> Get(string key) => SecureStorage.Default.GetAsync(key);

    public Task Set(string key, string value) => SecureStorage.Default.SetAsync(key, value);

    public void Remove(string key) => SecureStorage.Default.Remove(key);
}
