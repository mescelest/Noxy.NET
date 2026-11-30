namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The paths of the files of one zip, so that no two are the same: a name that is taken (ignoring case, as the systems a zip is opened on do) gets " (2)", " (3)" before its extension.
public sealed class ExportNameSet
{
    private readonly HashSet<string> _takenSet = new(StringComparer.OrdinalIgnoreCase);

    // The path to use for this one: the path itself when it is free.
    public string Add(string path)
    {
        string candidate = path;
        (string stem, string extension) = Split(path);

        for (int number = 2; !_takenSet.Add(candidate); number++) candidate = $"{stem} ({number}){extension}";

        return candidate;
    }

    // The extension is that of the file name, not a dot in a folder's name; a name that starts with its dot has none.
    private static (string Stem, string Extension) Split(string path)
    {
        int nameStart = path.LastIndexOf('/') + 1;
        int dot = path.LastIndexOf('.');

        return dot > nameStart ? (path[..dot], path[dot..]) : (path, string.Empty);
    }
}
