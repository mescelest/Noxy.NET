using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Remote;
using Noxy.NET.MediaPlayer.Application.Requests.Remote;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Services;

public class DeviceRegistryService(IOptions<ConfigRemote> configRemote) : IDeviceRegistryService
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Dictionary<Guid, RegisteredDevice>> _deviceMapByUser = [];
    private readonly Dictionary<string, (Guid UserID, Guid DeviceID)> _connectionMap = [];

    public event Func<Guid, Guid, Guid?, Task>? DeviceDisconnected;

    // Adds the device or replaces its earlier connection; a device that only changed connection keeps its session.
    public async Task<Guid?> Register(Guid userID, RequestRegisterDevice request, string connectionID)
    {
        string name = request.Name?.Trim() ?? throw new ArgumentException("A device needs a name.", nameof(request));
        Guid? replacedDeviceID = null;
        Guid? replacedSessionID = null;
        Guid? sessionID;
        lock (_lock)
        {
            // A connection is one device: registering another on it takes the first one off.
            if (_connectionMap.TryGetValue(connectionID, out (Guid UserID, Guid DeviceID) previous) && previous != (userID, request.DeviceID))
            {
                replacedSessionID = RemoveDevice(previous.UserID, previous.DeviceID);
                replacedDeviceID = previous.DeviceID;
            }

            if (!_deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap))
            {
                deviceMap = [];
                _deviceMapByUser[userID] = deviceMap;
            }

            if (deviceMap.TryGetValue(request.DeviceID, out RegisteredDevice? existing))
            {
                _connectionMap.Remove(existing.ConnectionID);
                existing.Name = name;
                existing.ConnectionID = connectionID;
            }
            else
            {
                if (deviceMap.Count >= configRemote.Value.MaxDeviceCount) throw new TooManyDevicesException();

                deviceMap[request.DeviceID] = new() { DeviceID = request.DeviceID, Name = name, ConnectionID = connectionID };
            }

            _connectionMap[connectionID] = (userID, request.DeviceID);
            sessionID = deviceMap[request.DeviceID].SessionID;
        }

        if (replacedDeviceID is { } replaced) await RaiseDeviceDisconnected(userID, replaced, replacedSessionID);

        return sessionID;
    }

    public void Rename(Guid userID, Guid deviceID, string name)
    {
        lock (_lock)
        {
            if (_deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap) && deviceMap.TryGetValue(deviceID, out RegisteredDevice? device)) device.Name = name.Trim();
        }
    }

    // Removes the device only when the connection is still its current one: a replaced connection's late disconnect changes nothing.
    public async Task Disconnect(string connectionID)
    {
        Guid userID;
        Guid deviceID;
        Guid? sessionID;
        lock (_lock)
        {
            if (!_connectionMap.TryGetValue(connectionID, out (Guid UserID, Guid DeviceID) found)) return;

            (userID, deviceID) = found;
            sessionID = RemoveDevice(userID, deviceID);
        }

        await RaiseDeviceDisconnected(userID, deviceID, sessionID);
    }

    public List<(Guid DeviceID, string Name, Guid? SessionID)> GetDeviceList(Guid userID)
    {
        lock (_lock)
        {
            if (!_deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap)) return [];

            return [.. deviceMap.Values.Select(x => (x.DeviceID, x.Name, x.SessionID))];
        }
    }

    public List<(Guid DeviceID, string Name)> GetMemberList(Guid userID, Guid sessionID)
    {
        lock (_lock)
        {
            if (!_deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap)) return [];

            return [.. deviceMap.Values.Where(x => x.SessionID == sessionID).Select(x => (x.DeviceID, x.Name))];
        }
    }

    public List<string> GetConnectionIDList(Guid userID, Guid sessionID)
    {
        lock (_lock)
        {
            if (!_deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap)) return [];

            return [.. deviceMap.Values.Where(x => x.SessionID == sessionID).Select(x => x.ConnectionID)];
        }
    }

    public Guid? GetSessionID(Guid userID, Guid deviceID)
    {
        lock (_lock)
        {
            return _deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap) && deviceMap.TryGetValue(deviceID, out RegisteredDevice? device) ? device.SessionID : null;
        }
    }

    public void SetSession(Guid userID, Guid deviceID, Guid? sessionID)
    {
        lock (_lock)
        {
            if (_deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap) && deviceMap.TryGetValue(deviceID, out RegisteredDevice? device)) device.SessionID = sessionID;
        }
    }

    public string? GetConnectionID(Guid userID, Guid deviceID)
    {
        lock (_lock)
        {
            return _deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap) && deviceMap.TryGetValue(deviceID, out RegisteredDevice? device) ? device.ConnectionID : null;
        }
    }

    public (Guid UserID, Guid DeviceID)? Find(string connectionID)
    {
        lock (_lock)
        {
            return _connectionMap.TryGetValue(connectionID, out (Guid UserID, Guid DeviceID) found) ? found : null;
        }
    }

    public bool IsOnline(Guid userID, Guid deviceID)
    {
        return GetConnectionID(userID, deviceID) is not null;
    }

    // Callers hold the lock. Returns the session the removed device was in.
    private Guid? RemoveDevice(Guid userID, Guid deviceID)
    {
        if (!_deviceMapByUser.TryGetValue(userID, out Dictionary<Guid, RegisteredDevice>? deviceMap)) return null;

        Guid? sessionID = null;
        if (deviceMap.Remove(deviceID, out RegisteredDevice? removed))
        {
            _connectionMap.Remove(removed.ConnectionID);
            sessionID = removed.SessionID;
        }

        if (deviceMap.Count == 0) _deviceMapByUser.Remove(userID);

        return sessionID;
    }

    private async Task RaiseDeviceDisconnected(Guid userID, Guid deviceID, Guid? sessionID)
    {
        Func<Guid, Guid, Guid?, Task>? handler = DeviceDisconnected;
        if (handler is null) return;

        foreach (Func<Guid, Guid, Guid?, Task> subscriber in handler.GetInvocationList().Cast<Func<Guid, Guid, Guid?, Task>>())
        {
            await subscriber(userID, deviceID, sessionID);
        }
    }
}
