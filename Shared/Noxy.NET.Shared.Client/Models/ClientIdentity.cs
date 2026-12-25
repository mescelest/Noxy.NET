namespace Noxy.NET.Shared.Client;

// What tells one app's sign-in from another's: the name on the screen, and the name its server answers the status check with.
public record ClientIdentity(string AppName, string ServerName, bool IsSignInOnly = false);
