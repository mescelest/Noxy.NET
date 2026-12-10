namespace Noxy.NET.PoE2ItemFilter.Application.Models;

// The settings after an import, and the names of what was left as it was.
public sealed record AppSettingsImport(AppSettings Settings, IReadOnlyList<string> SkippedList);
