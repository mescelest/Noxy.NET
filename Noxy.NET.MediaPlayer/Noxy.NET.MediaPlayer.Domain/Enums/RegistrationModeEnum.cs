namespace Noxy.NET.MediaPlayer.Domain.Enums;

/// <summary>Who may create an account on the server. Closed is the first value on purpose: nothing saved means closed.</summary>
public enum RegistrationModeEnum
{
    Closed = 0,
    InviteOnly = 1,
    Open = 2
}
