namespace Noxy.NET.MediaPlayer.Application.Models.Remote;

public class RegisteredDevice
{
    public required Guid DeviceID { get; init; }
    public required string Name { get; set; }
    public required string ConnectionID { get; set; }

    // The session the device is in; null when it plays alone and has not started one.
    public Guid? SessionID { get; set; }
}
