using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Extensions;

namespace Noxy.NET.Test.MediaPlayer.Playlists;

public class ResponsePlaylistDurationTest
{
    [Fact]
    public void ToResponse_CarriesTheDuration()
    {
        EntityPlaylist playlist = new() { UserID = Guid.CreateVersion7(), Name = "Mix" };

        Assert.Equal(TimeSpan.FromSeconds(210), playlist.ToResponse(2, TimeSpan.FromSeconds(210)).Duration);
    }
}
