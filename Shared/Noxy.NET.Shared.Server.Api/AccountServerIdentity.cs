namespace Noxy.NET.Shared.Server.Api;

/// <summary>The name GET /Auth/Status answers with, which tells an app what kind of server it has reached.</summary>
public sealed record AccountServerIdentity(string Name);
