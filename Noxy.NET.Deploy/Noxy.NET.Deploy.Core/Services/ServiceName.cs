using System.Text.RegularExpressions;

namespace Noxy.NET.Deploy.Services;

public static partial class ServiceName
{
    // For the attribute of a form model, which needs a constant.
    public const string PatternText = "^[a-z0-9][a-z0-9_.@-]*$";

    [GeneratedRegex(PatternText)]
    private static partial Regex Pattern();

    public static bool IsValid(string value) => Pattern().IsMatch(value);

    // The name ends up in commands and paths on the server, so only what a systemd unit name may hold gets through.
    public static string Validate(string value)
    {
        if (!Pattern().IsMatch(value)) throw new ArgumentException($"'{value}' is not a valid service name: use lowercase letters, digits, '_', '.', '@' and '-'.", nameof(value));
        return value;
    }
}
