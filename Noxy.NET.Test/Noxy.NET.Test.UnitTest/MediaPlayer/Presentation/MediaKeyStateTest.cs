using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class MediaKeyStateTest
{
    private static readonly MediaKeyState Playing = new(true, "Title", "Artist", TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(200));

    [Fact]
    public void IsOutdatedBy_APositionThatKeptTime_IsFalse()
    {
        Assert.False(Playing.IsOutdatedBy(Playing with { Position = TimeSpan.FromSeconds(40) }, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public void IsOutdatedBy_ASeek_IsTrue()
    {
        Assert.True(Playing.IsOutdatedBy(Playing with { Position = TimeSpan.FromSeconds(45) }, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public void IsOutdatedBy_APauseThatStandsStill_IsFalse()
    {
        MediaKeyState paused = Playing with { IsPlaying = false };

        Assert.False(paused.IsOutdatedBy(paused, TimeSpan.FromSeconds(60)));
    }

    [Fact]
    public void IsOutdatedBy_AnotherSongStateOrLength_IsTrue()
    {
        Assert.True(Playing.IsOutdatedBy(Playing with { IsPlaying = false }, TimeSpan.Zero));
        Assert.True(Playing.IsOutdatedBy(Playing with { Title = "Other" }, TimeSpan.Zero));
        Assert.True(Playing.IsOutdatedBy(Playing with { Artist = "Other" }, TimeSpan.Zero));
        Assert.True(Playing.IsOutdatedBy(Playing with { Duration = TimeSpan.FromSeconds(201) }, TimeSpan.Zero));
    }

    [Fact]
    public void IsOutdatedBy_APictureThatArrived_IsTrue()
    {
        Guid album = Guid.NewGuid();
        MediaKeyState waiting = Playing with { AlbumID = album };

        Assert.True(waiting.IsOutdatedBy(waiting with { Art = [1, 2, 3] }, TimeSpan.Zero));
    }

    [Fact]
    public void IsOutdatedBy_TheSamePictureAndAlbum_IsFalse()
    {
        MediaKeyState shown = Playing with { AlbumID = Guid.NewGuid(), Art = [1, 2, 3] };

        Assert.False(shown.IsOutdatedBy(shown with { Position = TimeSpan.FromSeconds(10) }, TimeSpan.Zero));
    }

    [Fact]
    public void IsOutdatedBy_AnotherAlbum_IsTrue()
    {
        MediaKeyState shown = Playing with { AlbumID = Guid.NewGuid(), Art = [1, 2, 3] };

        Assert.True(shown.IsOutdatedBy(shown with { AlbumID = Guid.NewGuid(), Art = null }, TimeSpan.Zero));
    }
}
