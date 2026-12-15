namespace Noxy.NET.Server.Models;

public record GoogleIdentity(string Subject, string Email, bool IsEmailVerified);
