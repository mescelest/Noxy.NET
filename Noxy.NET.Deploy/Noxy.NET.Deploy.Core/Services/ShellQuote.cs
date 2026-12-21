namespace Noxy.NET.Deploy.Services;

public static class ShellQuote
{
    // A value as one bash word: in single quotes, a single quote inside as '\'' .
    public static string Of(string value) => "'" + value.Replace("'", "'\\''") + "'";
}
