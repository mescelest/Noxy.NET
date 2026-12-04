namespace Noxy.NET.MediaPlayer.Presentation.Enums;

// What a user with the right to remove users can do to another account.
public enum UserRemovalActionEnum
{
    // Blocks the account at once; its data stays until the grace period ends.
    SoftRemove,

    // Makes a soft removed account active again.
    Restore,

    // Deletes the data of the account at once; it cannot be undone.
    HardRemove
}
