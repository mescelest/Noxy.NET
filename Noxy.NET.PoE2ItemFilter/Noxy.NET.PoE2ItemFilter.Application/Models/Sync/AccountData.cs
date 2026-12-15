namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

/// <summary>What the device keeps about its server.</summary>
/// <param name="IsLinked">The user has chosen what happens to the library that was on the device, so it now follows the server.</param>
/// <param name="Revision">The server's revision the copy on the device is based on; -1 when it is based on none.</param>
/// <param name="HasUnsent">The copy has changes the server has not taken.</param>
public record AccountData(string Address, string? Email, string? RefreshToken, bool IsLinked, long Revision, bool HasUnsent = false)
{
    public bool IsSignedIn => RefreshToken is not null;
}
