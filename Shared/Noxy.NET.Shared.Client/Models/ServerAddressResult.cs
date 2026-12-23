namespace Noxy.NET.Shared.Client;

// What a typed server address turned out to be, and the full address it stands for. No address when the text is none.
public record ServerAddressResult(ServerAddressStateEnum State, string? Address);
