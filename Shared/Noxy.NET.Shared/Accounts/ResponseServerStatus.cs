namespace Noxy.NET.Shared.Accounts;

// What GET /Auth/Status answers, so an app can tell its own kind of server from any other web server on an address.
public sealed record ResponseServerStatus
{
    // No default, so an answer that merely looks like JSON is not taken for ours.
    public string? Name { get; init; }
}
