namespace Noxy.NET.MediaPlayer.Domain.Enums;

// What a device does when it comes online while sessions of the account are running.
public enum SessionJoinModeEnum
{
    // Join the one session there is; with several, ask which.
    Join,

    // Always ask, even when there is only one.
    Ask,

    // Never join by itself: the device plays alone, in a session of its own.
    Own
}
