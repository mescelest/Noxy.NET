using Noxy.NET.MediaPlayer.Domain.Models;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class PlayingRowsTest
{
    [Fact]
    public void Library_MatchesTheRowOfThePlayingMediaFile()
    {
        Guid playing = Guid.CreateVersion7();
        Guid other = Guid.CreateVersion7();
        PlayingKey key = new(Guid.CreateVersion7(), playing, true);

        HashSet<Guid> result = PlayingRows.KeysOf(key, [(other, other), (playing, playing)]);

        Assert.Equal([playing], result);
    }

    [Fact]
    public void Playlist_FromThisPlaylist_HighlightsOnlyTheExactEntry()
    {
        Guid media = Guid.CreateVersion7();
        Guid firstEntry = Guid.CreateVersion7();
        Guid secondEntry = Guid.CreateVersion7();
        PlayingKey key = new(secondEntry, media, true);

        HashSet<Guid> result = PlayingRows.KeysOf(key, [(firstEntry, media), (secondEntry, media)]);

        Assert.Equal([secondEntry], result);
    }

    [Fact]
    public void Playlist_FromElsewhere_HighlightsEveryCopyOfTheSong()
    {
        Guid media = Guid.CreateVersion7();
        Guid firstEntry = Guid.CreateVersion7();
        Guid secondEntry = Guid.CreateVersion7();
        PlayingKey key = new(Guid.CreateVersion7(), media, true);

        HashSet<Guid> result = PlayingRows.KeysOf(key, [(firstEntry, media), (secondEntry, media)]);

        Assert.True(result.SetEquals([firstEntry, secondEntry]));
    }

    [Fact]
    public void NothingPlaying_HighlightsNothing()
    {
        Guid media = Guid.CreateVersion7();

        Assert.Empty(PlayingRows.KeysOf(PlayingKey.None, [(media, media)]));
    }

    [Fact]
    public void ThePlayingSongNotInTheList_HighlightsNothing()
    {
        Guid media = Guid.CreateVersion7();
        PlayingKey key = new(Guid.CreateVersion7(), Guid.CreateVersion7(), true);

        Assert.Empty(PlayingRows.KeysOf(key, [(media, media)]));
    }

    [Fact]
    public void From_ASnapshotWithNoCurrentItem_IsNone()
    {
        Assert.Equal(PlayingKey.None, PlayingKey.From(PlayerSnapshot.Disabled));
    }

    [Fact]
    public void From_CopiesTheItemTheMediaFileAndTheState()
    {
        QueueItem item = new(Guid.CreateVersion7(), Guid.CreateVersion7());
        PlayerSnapshot snapshot = PlayerSnapshot.Disabled with { Current = item, IsPlaying = true };

        PlayingKey key = PlayingKey.From(snapshot);

        Assert.Equal(new(item.ItemID, item.MediaFileID, true), key);
    }
}
