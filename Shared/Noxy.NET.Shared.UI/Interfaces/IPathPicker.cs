using Noxy.NET.Shared.UI.Enums;

namespace Noxy.NET.Shared.UI.Interfaces;

// How the user chooses a folder or a file of their machine. The app registers the one of its platform.
public interface IPathPicker
{
    // The chosen path, or null when the user cancelled. The dialog starts at the current path, if there is one. The extension, without a dot, limits which files are offered.
    Task<string?> Pick(PathKindEnum kind, string? current, string? extension = null);

    bool Exists(PathKindEnum kind, string path);
}
