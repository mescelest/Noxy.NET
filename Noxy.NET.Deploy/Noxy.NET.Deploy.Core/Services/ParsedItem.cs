namespace Noxy.NET.Deploy.Services;

public record ParsedItem(ParsedKindEnum Kind, string Text, int ExitCode = 0);
