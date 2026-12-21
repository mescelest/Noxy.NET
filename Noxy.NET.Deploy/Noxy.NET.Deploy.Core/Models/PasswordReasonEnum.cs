namespace Noxy.NET.Deploy.Models;

// What a password is asked for.
public enum PasswordReasonEnum
{
    // The SSH login of the server.
    Login,

    // sudo on the server.
    Sudo
}
