namespace Noxy.NET.Server.Models;

public record RefreshToken(string Token, string Hash, DateTime TimeExpires);
