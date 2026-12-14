using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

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

    // Like Check, for a text that may leave out the scheme: says which of the addresses it stands for answered. All are asked at once, the preferred one is waited for first.
    // Nothing answering gives the preferred address, a text that is no address gives none, and null means cancelled.
    public async Task<ServerAddressResult?> Find(string? text, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> candidateList;
        try
        {
            candidateList = (text ?? string.Empty).ServerAddressCandidates();
        }
        catch (ArgumentException)
        {
            return new(ServerAddressStateEnum.Invalid, null);
        }

        List<(string Address, Task<bool> Answer)> probeList = [.. candidateList.Select(x => (x, clientAuthApi.Probe(x, cancellationToken)))];
        foreach ((string address, Task<bool> answer) in probeList)
        {
            bool reachable = await answer;
            if (cancellationToken.IsCancellationRequested) return null;
            if (reachable) return new(ServerAddressStateEnum.Reachable, address);
        }

        return new(ServerAddressStateEnum.Unreachable, candidateList[0]);
    }
}
