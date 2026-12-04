namespace Noxy.NET.MediaPlayer.Domain.Enums;

public enum UserStateEnum
{
    Active = 0,

    /// <summary>Cannot sign in; the data is kept until the grace period ends.</summary>
    SoftRemoved = 1,

    /// <summary>The data is gone; the row stays with the email so the person can never sign up again.</summary>
    HardRemoved = 2
}
