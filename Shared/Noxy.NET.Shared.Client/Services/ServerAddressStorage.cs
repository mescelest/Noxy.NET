using System.Text.Json;

namespace Noxy.NET.Shared.Client;

public class ServerAddressStorage(IKeyValueStore store, ClientKeys keys) : IServerAddressStorage
{
    public event Action? Changed;

    // The address in use that is not saved yet: kept in memory only, so a new start of the app drops it.
    private string? _trying;

    public Task<string?> GetAddress()
    {
        return Task.FromResult(_trying ?? ReadCurrent());
    }

    public Task SetAddress(string address)
    {
        string normalized = address.NormalizeServerAddress();
        _trying = null;

        List<string> list = ReadList();
        if (!list.Contains(normalized))
        {
            list.Add(normalized);
            WriteList(list);
        }

        store.Set(keys.ServerAddress, normalized);
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task ClearAddress()
    {
        _trying = null;
        store.Remove(keys.ServerAddress);
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task<List<string>> GetAddressList()
    {
        return Task.FromResult(ReadList());
    }

    public Task ReplaceAddress(string oldAddress, string newAddress)
    {
        string normalized = newAddress.NormalizeServerAddress();

        List<string> list = ReadList();
        int index = list.IndexOf(oldAddress);
        if (index < 0) throw new InvalidOperationException(ClientTexts.ServerAddressNotSaved);
        if (normalized != oldAddress && list.Contains(normalized)) throw new InvalidOperationException(ClientTexts.ServerAddressAlreadySaved);

        _trying = null;
        list[index] = normalized;
        WriteList(list);

        if (ReadCurrent() == oldAddress)
        {
            store.Set(keys.ServerAddress, normalized);
        }

        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task RemoveAddress(string address)
    {
        List<string> list = ReadList();
        _trying = null;
        if (list.Remove(address))
        {
            WriteList(list);
        }

        if (ReadCurrent() == address)
        {
            store.Remove(keys.ServerAddress);
        }

        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task TryAddress(string address)
    {
        string normalized = address.NormalizeServerAddress();
        if (ReadList().Contains(normalized)) return SetAddress(normalized);

        _trying = normalized;
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task ConfirmAddress()
    {
        if (_trying is null) return Task.CompletedTask;

        string address = _trying;
        List<string> list = ReadList();
        list.Add(address);
        WriteList(list);
        store.Set(keys.ServerAddress, address);
        _trying = null;
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    private string? ReadCurrent()
    {
        string? address = store.Get(keys.ServerAddress);

        return string.IsNullOrEmpty(address) ? null : address;
    }

    // The address in use is always part of the list, which also covers an address saved before the list existed.
    private List<string> ReadList()
    {
        List<string> list;
        try
        {
            list = JsonSerializer.Deserialize<List<string>>(store.Get(keys.ServerAddressList) ?? string.Empty) ?? [];
        }
        catch (JsonException)
        {
            list = [];
        }

        string? current = ReadCurrent();
        if (current is not null && !list.Contains(current))
        {
            list.Add(current);
        }

        return list;
    }

    private void WriteList(List<string> list)
    {
        store.Set(keys.ServerAddressList, JsonSerializer.Serialize(list));
    }
}
