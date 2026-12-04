namespace Noxy.NET.MediaPlayer.Presentation.Enums;

// Why the removals of a user are off now: the menu still shows them, and says why.
public enum UserRemovalBlockEnum
{
    // The caller's own account.
    IsOwn,

    // A super admin cannot be removed.
    IsSuperAdmin,

    // The data is gone already; nothing is left to do.
    IsDeleted
}
