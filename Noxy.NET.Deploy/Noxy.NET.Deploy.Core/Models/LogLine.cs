namespace Noxy.NET.Deploy.Models;

// One line of the log. Anything that reaches one has been through the SecretMasker.
public record LogLine(string Text, LogLevelEnum Level);
