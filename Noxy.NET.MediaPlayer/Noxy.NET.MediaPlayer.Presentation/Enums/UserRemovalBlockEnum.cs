namespace Noxy.NET.MediaPlayer.Presentation.Enums;

// Why the removals of a user are off now: the menu still shows them, and says why.
public enum UserRemovalBlockEnum
{
    // The caller's own account.
    IsOwn,

    // An administrator cannot be removed.
    IsAdministrator,

    // The data is gone already; nothing is left to do.
    IsDeleted
}
