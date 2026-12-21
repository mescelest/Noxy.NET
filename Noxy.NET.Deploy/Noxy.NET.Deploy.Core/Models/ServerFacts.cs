using System.Globalization;
using System.Text.RegularExpressions;
using Noxy.NET.Deploy.Exceptions;

namespace Noxy.NET.Deploy.Models;

// What the server tells about itself: the output of the facts command (see ServerProbe).
public partial record ServerFacts(string Runtime, int MemoryMb)
{
    // Below this a server gets a swap file by default.
    public const int LowMemoryMb = 2000;

    private static readonly Dictionary<string, string> RuntimeMap = new()
    {
        ["aarch64"] = "linux-arm64",
        ["armv7l"] = "linux-arm",
        ["x86_64"] = "linux-x64"
    };

    [GeneratedRegex(@"^(\w+)=(.*)$")]
    private static partial Regex KeyValue();

    [GeneratedRegex(@"^MemTotal:\s+(\d+)")]
    private static partial Regex MemTotal();

    public bool LowMemory => MemoryMb < LowMemoryMb;

    public static ServerFacts Parse(IEnumerable<string> lineList)
    {
        Dictionary<string, string> map = [];
        long memoryKb = 0;
        foreach (string line in lineList)
        {
            Match pair = KeyValue().Match(line);
            if (pair.Success)
            {
                map[pair.Groups[1].Value] = pair.Groups[2].Value.Trim();
                continue;
            }

            Match memory = MemTotal().Match(line);
            if (memory.Success) memoryKb = long.Parse(memory.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        if (map.GetValueOrDefault("APT", "").Length == 0) throw new UnsupportedServerException("This server has no apt-get. The tool supports Debian-based systems (Raspberry Pi OS, Debian, Ubuntu).");
        if (map.GetValueOrDefault("SYSTEMD", "").Length == 0) throw new UnsupportedServerException("This server has no systemd, which the tool uses to run the API as a service.");

        string architecture = map.GetValueOrDefault("ARCH", "");
        if (!RuntimeMap.TryGetValue(architecture, out string? runtime)) throw new UnsupportedServerException($"Unsupported architecture '{architecture}'.");

        return new(runtime, (int)Math.Round(memoryKb / 1024.0));
    }
}
