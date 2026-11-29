namespace Noxy.NET.MediaPlayer.Presentation.Models;

public static class PlayingRows
{
    // The rows that show the playing song. A row whose key is the playing item's own ID is that exact item (a playlist entry is its queue item's ID); without one, every row of the same media file shows it (the Library, and a playlist the queue did not come from).
    public static HashSet<Guid> KeysOf(PlayingKey playing, IEnumerable<(Guid Key, Guid MediaFileID)> rowList)
    {
        if (playing.ItemID is not { } itemID || playing.MediaFileID is not { } mediaFileID) return [];

        List<(Guid Key, Guid MediaFileID)> rows = [.. rowList];
        if (rows.Any(x => x.Key == itemID)) return [itemID];

        return [.. rows.Where(x => x.MediaFileID == mediaFileID).Select(x => x.Key)];
    }
}
