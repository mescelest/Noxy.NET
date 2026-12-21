namespace Noxy.NET.Deploy.Models;

// What the user chose for an action: the ticked options, the administrator email when the action asked for one, and the port or the folder when it asked for that.
public record ActionInput(IReadOnlySet<string> Ticked, string AdminEmail = "", int? Port = null, string? Folder = null);
