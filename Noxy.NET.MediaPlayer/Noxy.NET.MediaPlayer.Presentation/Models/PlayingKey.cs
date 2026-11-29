namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The part of the player a list needs to mark the playing song. A page that watches only this does not redraw on each tick of the position.
public record PlayingKey(Guid? ItemID, Guid? MediaFileID, bool IsPlaying)
{
    public static PlayingKey None { get; } = new(null, null, false);

    public static PlayingKey From(PlayerSnapshot snapshot)
    {
        return snapshot.Current is { } current ? new(current.ItemID, current.MediaFileID, snapshot.IsPlaying) : None;
    }
}
