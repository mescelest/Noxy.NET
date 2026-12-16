namespace Noxy.NET.Shared.Server.Exceptions;

/// <summary>The code is unknown, expired, revoked, used, or for another email. The reason is never given.</summary>
public class InvalidInviteException() : Exception("The invite is not valid.");
