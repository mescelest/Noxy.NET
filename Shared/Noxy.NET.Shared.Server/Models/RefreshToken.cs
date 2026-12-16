namespace Noxy.NET.Shared.Server.Models;

public record RefreshToken(string Token, string Hash, DateTime TimeExpires);
