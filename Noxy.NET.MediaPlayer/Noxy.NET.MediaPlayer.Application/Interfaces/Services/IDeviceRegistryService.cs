using Noxy.NET.MediaPlayer.Application.Requests.Remote;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

// The online devices of every account, the connection each one is on and the session each one is in.
public interface IDeviceRegistryService
{
    // Raised after a device's current connection went away: the user, the device, and the session it was in (null for none).
    event Func<Guid, Guid, Guid?, Task>? DeviceDisconnected;

    // Adds the device or replaces its earlier connection. Returns the session the device is in afterwards: the one it was already in when it only changed connection, otherwise null.
    Task<Guid?> Register(Guid userID, RequestRegisterDevice request, string connectionID);

    // Gives an online device another name. A device that is not online is ignored.
    void Rename(Guid userID, Guid deviceID, string name);

    Task Disconnect(string connectionID);

    // Every online device of the account with the session it is in (null for none).
    List<(Guid DeviceID, string Name, Guid? SessionID)> GetDeviceList(Guid userID);

    // The devices that are in the session.
    List<(Guid DeviceID, string Name)> GetMemberList(Guid userID, Guid sessionID);

    // The connections of the devices that are in the session.
    List<string> GetConnectionIDList(Guid userID, Guid sessionID);

    Guid? GetSessionID(Guid userID, Guid deviceID);

    // Puts the device in a session, or in none with null. A device that is not online is ignored.
    void SetSession(Guid userID, Guid deviceID, Guid? sessionID);

    string? GetConnectionID(Guid userID, Guid deviceID);

    (Guid UserID, Guid DeviceID)? Find(string connectionID);

    bool IsOnline(Guid userID, Guid deviceID);
}
