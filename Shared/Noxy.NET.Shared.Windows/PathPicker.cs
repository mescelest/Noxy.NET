using Noxy.NET.Shared.UI.Enums;
using Noxy.NET.Shared.UI.Interfaces;

namespace Noxy.NET.Shared.Windows;

public class PathPicker : IPathPicker
{
    public Task<string?> Pick(PathKindEnum kind, string? current, string? extension = null)
    {
        return kind switch
        {
            PathKindEnum.Folder => ShellFileDialog.PickFolder(current),
            PathKindEnum.File => ShellFileDialog.PickFile(Path.GetDirectoryName(current), extension),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }

    public bool Exists(PathKindEnum kind, string path)
    {
        return kind switch
        {
            PathKindEnum.Folder => Directory.Exists(path),
            PathKindEnum.File => File.Exists(path),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }
}
