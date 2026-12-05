namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The name of a server as the user is shown it: the host of its address, with the port only when it is not the standard one of the scheme ("music.example.com", "192.0.2.10:5000"). A server has no name of its own, only an address. It never changes.
public sealed record ServerName(string Text)
{
    // Null when there is no address, or it is not an absolute one.
    public static ServerName? Of(string? address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? uri)) return null;

        return new(uri.Authority);
    }
}
