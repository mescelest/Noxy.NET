using Noxy.NET.MediaPlayer.Presentation.Services;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class UploadTargetServiceTest
{
    private readonly UploadTargetService _service = new();
    private int _changedCount;

    public UploadTargetServiceTest()
    {
        _service.Changed += () => _changedCount++;
    }

    [Fact]
    public void PlaylistID_IsNullUntilOneIsSet()
    {
        Assert.Null(_service.PlaylistID);
    }

    [Fact]
    public void SetPlaylist_SetsIt_AndRaisesChanged()
    {
        Guid id = Guid.NewGuid();

        _service.SetPlaylist(id);

        Assert.Equal(id, _service.PlaylistID);
        Assert.Equal(1, _changedCount);
    }

    [Fact]
    public void SetPlaylist_WithTheSamePlaylist_RaisesNothing()
    {
        Guid id = Guid.NewGuid();
        _service.SetPlaylist(id);

        _service.SetPlaylist(id);

        Assert.Equal(1, _changedCount);
    }

    [Fact]
    public void ClearPlaylist_ClearsTheOneThatIsSet_AndRaisesChanged()
    {
        Guid id = Guid.NewGuid();
        _service.SetPlaylist(id);

        _service.ClearPlaylist(id);

        Assert.Null(_service.PlaylistID);
        Assert.Equal(2, _changedCount);
    }

    [Fact]
    public void ClearPlaylist_OfAPlaylistThatIsNotTheOneSet_ChangesNothing()
    {
        Guid current = Guid.NewGuid();
        _service.SetPlaylist(current);

        // The page of the playlist that was left is cleaned up after the next one has set itself.
        _service.ClearPlaylist(Guid.NewGuid());

        Assert.Equal(current, _service.PlaylistID);
        Assert.Equal(1, _changedCount);
    }
}
