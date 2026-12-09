namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the system media overlay shows: the same as the player bar.
public sealed record MediaKeyState(bool IsPlaying, string Title, string Artist, TimeSpan Position = default, TimeSpan Duration = default)
{
    // How far the position may be from where the overlay has counted itself to before it is told again.
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(2);

    // Whether the overlay, told this state the elapsed time ago, has to be told the next one. While playing it counts the position on by itself.
    public bool IsOutdatedBy(MediaKeyState next, TimeSpan elapsed)
    {
        if (IsPlaying != next.IsPlaying || Title != next.Title || Artist != next.Artist || Duration != next.Duration) return true;

        TimeSpan expected = IsPlaying ? Position + elapsed : Position;

        return (next.Position - expected).Duration() > Tolerance;
    }
}
