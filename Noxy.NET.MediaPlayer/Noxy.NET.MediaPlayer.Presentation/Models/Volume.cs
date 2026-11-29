namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The volume of the player, in percent, with the rule of muting: muting sets it to 0 and remembers the level it had, and unmuting puts that level back. A level of 0 from the slider is muted too. When there is nothing to go back to, unmuting uses the level of the user's setting. It never changes: a change gives a new volume.
public sealed record Volume(int Percent, int RememberedPercent, int UnmutePercent)
{
    private const int MinimumUnmutePercent = 1;
    private const int MaximumPercent = 100;

    public bool IsMuted => Percent == 0;

    // The remembered level is the volume while it is above zero; at zero it is what it was (the earlier level), or the unmute level when it was never above zero.
    public static Volume Of(int percent, int rememberedPercent, int unmutePercent)
    {
        int unmute = Math.Clamp(unmutePercent, MinimumUnmutePercent, MaximumPercent);
        int level = Math.Clamp(percent, 0, MaximumPercent);
        int before = Math.Clamp(rememberedPercent, 0, MaximumPercent);
        int remembered = level > 0 ? level : before > 0 ? before : unmute;

        return new(level, remembered, unmute);
    }

    public Volume Toggle() => IsMuted ? Of(RememberedPercent, RememberedPercent, UnmutePercent) : Of(0, Percent, UnmutePercent);

    // The slider was moved (or dropped on a level).
    public Volume WithPercent(int percent) => Of(percent, RememberedPercent, UnmutePercent);
}
