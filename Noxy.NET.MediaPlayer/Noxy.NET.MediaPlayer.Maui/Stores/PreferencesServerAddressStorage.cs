using System.Text.Json;
using Noxy.NET.MediaPlayer.Maui.Resources;
using Noxy.NET.MediaPlayer.Presentation;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;

namespace Noxy.NET.MediaPlayer.Maui.Stores;

public class PreferencesServerAddressStorage : IServerAddressStorage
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

        Preferences.Default.Set(PresentationConstants.ServerAddressKey, normalized);
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    public Task ClearAddress()
    {
        _trying = null;
        Preferences.Default.Remove(PresentationConstants.ServerAddressKey);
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
        if (index < 0) throw new InvalidOperationException(MauiTexts.ServerAddressNotSaved);
        if (normalized != oldAddress && list.Contains(normalized)) throw new InvalidOperationException(MauiTexts.ServerAddressAlreadySaved);

        _trying = null;
        list[index] = normalized;
        WriteList(list);

        if (ReadCurrent() == oldAddress)
        {
            Preferences.Default.Set(PresentationConstants.ServerAddressKey, normalized);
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
            Preferences.Default.Remove(PresentationConstants.ServerAddressKey);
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
        Preferences.Default.Set(PresentationConstants.ServerAddressKey, address);
        _trying = null;
        Changed?.Invoke();

        return Task.CompletedTask;
    }

    private static string? ReadCurrent()
    {
        string address = Preferences.Default.Get(PresentationConstants.ServerAddressKey, string.Empty);

        return string.IsNullOrEmpty(address) ? null : address;
    }

    // The address in use is always part of the list, which also covers an address saved before the list existed.
    private static List<string> ReadList()
    {
        List<string> list;
        try
        {
            list = JsonSerializer.Deserialize<List<string>>(Preferences.Default.Get(PresentationConstants.ServerAddressListKey, string.Empty)) ?? [];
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

    private static void WriteList(List<string> list)
    {
        Preferences.Default.Set(PresentationConstants.ServerAddressListKey, JsonSerializer.Serialize(list));
    }
}
