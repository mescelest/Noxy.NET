using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeServerAddressStorage(string? address = "https://server.example") : IServerAddressStorage
{
    private readonly List<string> _addressList = address is null ? [] : [address];

    public event Action? Changed;

    public string? Address { get; set; } = address;

    // How often ConfirmAddress was called with an address trying.
    public int ConfirmedCount { get; private set; }

    // The address in use that is not saved yet, or null.
    private string? _trying;

    public Task<string?> GetAddress()
    {
        return Task.FromResult(_trying ?? Address);
    }

    public Task SetAddress(string address)
    {
        string normalized = address.NormalizeServerAddress();
        if (!_addressList.Contains(normalized))
        {
            _addressList.Add(normalized);
        }

        _trying = null;
        Address = normalized;
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public Task ClearAddress()
    {
        _trying = null;
        Address = null;
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public Task<List<string>> GetAddressList()
    {
        return Task.FromResult(new List<string>(_addressList));
    }

    public Task ReplaceAddress(string oldAddress, string newAddress)
    {
        string normalized = newAddress.NormalizeServerAddress();
        int index = _addressList.IndexOf(oldAddress);
        if (index < 0) throw new InvalidOperationException("The server address is not saved.");
        if (normalized != oldAddress && _addressList.Contains(normalized)) throw new InvalidOperationException("This server is already saved.");

        _addressList[index] = normalized;
        if (Address == oldAddress)
        {
            Address = normalized;
        }

        _trying = null;
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public Task RemoveAddress(string address)
    {
        _addressList.Remove(address);
        if (Address == address)
        {
            Address = null;
        }

        _trying = null;
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public Task TryAddress(string address)
    {
        string normalized = address.NormalizeServerAddress();
        if (_addressList.Contains(normalized)) return SetAddress(normalized);

        _trying = normalized;
        Changed?.Invoke();
        return Task.CompletedTask;
    }

    public Task ConfirmAddress()
    {
        if (_trying is null) return Task.CompletedTask;

        ConfirmedCount++;
        _addressList.Add(_trying);
        Address = _trying;
        _trying = null;
        Changed?.Invoke();
        return Task.CompletedTask;
    }
}
