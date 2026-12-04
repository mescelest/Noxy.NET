namespace Noxy.NET.MediaPlayer.Presentation.Enums;

// Why a role cannot be deleted now.
public enum RoleDeleteBlockEnum
{
    // Users still have the role: they have to be moved to another role or none first.
    InUse,

    // New accounts get it.
    IsDefault,

    // The caller's own role.
    IsOwn
}
