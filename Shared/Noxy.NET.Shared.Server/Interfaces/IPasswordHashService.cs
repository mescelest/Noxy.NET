namespace Noxy.NET.Shared.Server.Interfaces;

public interface IPasswordHashService
{
    string Hash(string password);
    bool Verify(string password, string? storedHash);
}
