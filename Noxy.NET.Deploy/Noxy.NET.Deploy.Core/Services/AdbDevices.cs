using System.Text.RegularExpressions;

namespace Noxy.NET.Deploy.Services;

// The devices "adb devices" lists, and whether exactly one of them can be installed to.
public partial class AdbDevices
{
    private AdbDevices(IReadOnlyList<string> lineList) => LineList = lineList;

    // Each as "serial<TAB>state".
    public IReadOnlyList<string> LineList { get; }

    // The serial of the one device, or null when there is none or more than one.
    public string? Serial => LineList.Count == 1 ? LineList[0].Split('\t')[0] : null;

    // Why the phone cannot be installed to, or null when it can.
    public string? Problem => LineList.Count switch
    {
        0 => "No phone found. Connect it over USB with USB debugging on.",
        > 1 => "More than one device is connected. Disconnect all but the phone.",
        _ => OneDeviceProblem(LineList[0])
    };

    public static AdbDevices Parse(IEnumerable<string> lineList) => new(lineList.Where(line => DevicePattern().IsMatch(line)).ToList());

    private static string? OneDeviceProblem(string line)
    {
        if (line.Contains("\tunauthorized", StringComparison.Ordinal)) return "Allow USB debugging on the phone, then run this again.";
        return line.TrimEnd().EndsWith("\tdevice", StringComparison.Ordinal) ? null : $"The phone is not ready: {line}";
    }

    [GeneratedRegex(@"^\S+\t")]
    private static partial Regex DevicePattern();
}
