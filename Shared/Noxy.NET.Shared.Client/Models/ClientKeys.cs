namespace Noxy.NET.Shared.Client;

// Where one app keeps its server addresses and its session.
public record ClientKeys(string ServerAddress, string ServerAddressList, string RefreshToken, string SignInMethod);
