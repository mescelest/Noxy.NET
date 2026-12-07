using Noxy.NET.MediaPlayer.Domain.Responses.Remote;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SessionEntryTest
{
    private static ResponseSession Session(string? title, string? artist)
    {
        return new()
        {
            SessionID = Guid.CreateVersion7(), Title = title, Artist = artist, AlbumID = Guid.CreateVersion7(), IsPlaying = true,
            MemberList = [new() { DeviceID = Guid.CreateVersion7(), Name = "Laptop", IsActive = true }, new() { DeviceID = Guid.CreateVersion7(), Name = "Phone", IsActive = false }]
        };
    }

    [Fact]
    public void Of_CopiesTheSession_AndMarksTheActiveMemberAsThePlayer()
    {
        ResponseSession session = Session("Midnight City", "M83");

        SessionEntry entry = SessionEntry.Of(session, true);

        Assert.Equal(session.SessionID, entry.SessionID);
        Assert.Equal("Midnight City", entry.Title);
        Assert.Equal("M83", entry.Artist);
        Assert.Equal(session.AlbumID, entry.AlbumID);
        Assert.True(entry.IsPlaying);
        Assert.True(entry.IsOwn);
        Assert.Equal([("Laptop", true), ("Phone", false)], entry.MemberList.Select(x => (x.Name, x.IsPlayer)).ToList());
        Assert.Equal(session.MemberList.Select(x => x.DeviceID), entry.MemberList.Select(x => x.DeviceID));
    }

    [Fact]
    public void Of_ASessionThatPlaysNothing_HasEmptyTexts_NotNull()
    {
        SessionEntry entry = SessionEntry.Of(Session(null, null), false);

        Assert.Equal(string.Empty, entry.Title);
        Assert.Equal(string.Empty, entry.Artist);
        Assert.False(entry.IsOwn);
    }
}
