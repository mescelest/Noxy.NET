namespace Noxy.NET.Deploy.Models;

// An SSH user and the key file on this PC that logs in as it. A server is logged in to as its user, with that user's key. Never a password.
public record Login(string User, string KeyFile)
{
    public const string DefaultUser = "pi";

    // The user of a Raspberry Pi, with the key `ssh-keygen` makes by default. Also the key for a user that has no login of its own.
    public static Login Default => new(DefaultUser, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh", "id_ed25519"));
}
