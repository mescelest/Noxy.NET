namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

/// <summary>What the device keeps about its server.</summary>
/// <param name="IsLinked">The user has chosen what happens to the library that was on the device, so it now follows the server.</param>
public record AccountData(string Address, string? Email, string? RefreshToken, bool IsLinked)
{
    public bool IsSignedIn => RefreshToken is not null;
}
