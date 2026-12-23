namespace Noxy.NET.Test.SharedClient;

public sealed class MemoryKeyValueStore : IKeyValueStore
{
    public Dictionary<string, string> ValueMap { get; } = [];

    public string? Get(string key) => ValueMap.GetValueOrDefault(key);

    public void Set(string key, string value) => ValueMap[key] = value;

    public void Remove(string key) => ValueMap.Remove(key);
}

public sealed class MemorySecretStore : ISecretStore
{
    public Dictionary<string, string> ValueMap { get; } = [];
    public bool IsUnreadable { get; set; }

    public Task<string?> Get(string key) => IsUnreadable ? throw new InvalidOperationException("Unreadable.") : Task.FromResult(ValueMap.GetValueOrDefault(key));

    public Task Set(string key, string value)
    {
        ValueMap[key] = value;

        return Task.CompletedTask;
    }

    public void Remove(string key) => ValueMap.Remove(key);
}
