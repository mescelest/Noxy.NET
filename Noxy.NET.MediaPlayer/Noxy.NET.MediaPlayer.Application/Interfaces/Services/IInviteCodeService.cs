namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IInviteCodeService
{
    // A new random code, URL-safe, with at least 128 bits of randomness.
    string NewCode();

    // What is stored for a code. A code works like a password: only this is kept, and codes are compared by it.
    string Hash(string code);
}
