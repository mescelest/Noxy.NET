namespace Noxy.NET.MediaPlayer.Presentation.Models;

// A device inside a session, as the device list shows it.
public sealed record SessionMember(Guid DeviceID, string Name, bool IsPlayer);
