namespace Noxy.NET.MediaPlayer.Domain.Responses.Authentication;

// What GET /Auth/Status answers, so an app can tell a Noxy MediaPlayer server from any other web server on an address.
public sealed record ResponseServerStatus
{
    public const string Identity = "Noxy.NET.MediaPlayer";

    // No default, so an answer that merely looks like JSON is not taken for ours.
    public string? Name { get; init; }
}
