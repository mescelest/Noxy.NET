using Noxy.NET.Deploy.Exceptions;
using Noxy.NET.Deploy.Interfaces;
using Noxy.NET.Deploy.Models;

namespace Noxy.NET.Deploy.Services;

// Asks the server what it is: architecture, apt, systemd, memory. A server the tool cannot set up is refused with the reason (UnsupportedServerException).
public static class ServerProbe
{
    public const string FactsCommand = "echo ARCH=$(uname -m); echo APT=$(command -v apt-get); echo SYSTEMD=$(command -v systemctl); grep MemTotal /proc/meminfo";

    public static async Task<ServerFacts> Detect(IRemoteSession remote, CancellationToken token)
    {
        List<string> lineList = [];
        int code = await remote.Run(FactsCommand, line => lineList.Add(line.Text), token);
        if (code != 0) throw new DeployStepException($"The server could not be asked about itself (exit code {code}).");

        return ServerFacts.Parse(lineList);
    }
}
