using Noxy.NET.MediaPlayer.Domain.Responses.Remote;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// A live session as the device list shows it: what it plays and the devices inside. IsOwn is the session this device is in.
public sealed record SessionEntry(Guid SessionID, string Title, string Artist, Guid? AlbumID, bool IsPlaying, bool IsOwn, List<SessionMember> MemberList)
{
    public static SessionEntry Of(ResponseSession session, bool isOwn)
    {
        return new(session.SessionID, session.Title ?? string.Empty, session.Artist ?? string.Empty, session.AlbumID, session.IsPlaying, isOwn, [.. session.MemberList.Select(x => new SessionMember(x.DeviceID, x.Name, x.IsActive))]);
    }
}
