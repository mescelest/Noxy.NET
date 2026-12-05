using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

// Finds out what a server address typed by the user is worth, without ever changing the address in use.
public class ServerAddressCheck(IAuthApiClient clientAuthApi)
{
    // Null when the check was cancelled, because a newer one has taken over: such an answer must not be shown.
    public async Task<ServerAddressStateEnum?> Check(string? text, CancellationToken cancellationToken)
    {
        string address;
        try
        {
            address = (text ?? string.Empty).NormalizeServerAddress();
        }
        catch (ArgumentException)
        {
            return ServerAddressStateEnum.Invalid;
        }

        bool reachable = await clientAuthApi.Probe(address, cancellationToken);
        if (cancellationToken.IsCancellationRequested) return null;

        return reachable ? ServerAddressStateEnum.Reachable : ServerAddressStateEnum.Unreachable;
    }
}
