using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What a typed server address turned out to be, and the full address it stands for. No address when the text is none.
public record ServerAddressResult(ServerAddressStateEnum State, string? Address);
