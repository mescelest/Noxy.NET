namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the system media overlay shows: the same as the player bar.
// Art is the album's picture as a JPEG, or null while it is loading or the album has none. It is the same array until the picture changes, so it is compared by reference.
public sealed record MediaKeyState(bool IsPlaying, string Title, string Artist, TimeSpan Position = default, TimeSpan Duration = default, Guid? AlbumID = null, byte[]? Art = null)
{
    // How far the position may be from where the overlay has counted itself to before it is told again.
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(2);

    // Whether the overlay, told this state the elapsed time ago, has to be told the next one. While playing it counts the position on by itself.
    public bool IsOutdatedBy(MediaKeyState next, TimeSpan elapsed)
    {
        if (IsPlaying != next.IsPlaying || Title != next.Title || Artist != next.Artist || Duration != next.Duration || AlbumID != next.AlbumID || !ReferenceEquals(Art, next.Art)) return true;

        TimeSpan expected = IsPlaying ? Position + elapsed : Position;

        return (next.Position - expected).Duration() > Tolerance;
    }
}
