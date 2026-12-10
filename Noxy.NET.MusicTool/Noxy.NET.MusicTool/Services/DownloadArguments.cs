using Noxy.NET.MusicTool.Models;

namespace Noxy.NET.MusicTool.Services;

public static class DownloadArguments
{
    // The tool writes the id of a song here only once it is completely done, which tells a half-converted MP3 from a finished one.
    public const string FileFinished = "finished.txt";

    // Joined with a backslash, not Path.Combine: the tools are Windows programs.
    public static IReadOnlyList<string> Build(DownloadRequest request, string folderTools, string folderTemp)
    {
        List<string> list =
        [
            "--ignore-config", "--newline", "--encoding", "utf-8",
            "-x", "--audio-format", "mp3",
            "--write-info-json", "--write-thumbnail", "--convert-thumbnails", "jpg", "--no-write-playlist-metafiles",
            "--js-runtimes", $@"deno:{folderTools}\deno.exe",
            "-o", $@"{folderTemp}\%(id)s.%(ext)s",
            "--no-simulate", "--print-to-file", "after_move:%(id)s", $@"{folderTemp}\{FileFinished}"
        ];

        if (!request.IsPlaylist) list.Add("--no-playlist");
        else
        {
            list.AddRange(["--yes-playlist", "--ignore-errors"]);
            if (request.Songs.Argument is { } songs) list.AddRange(["--playlist-items", songs]);
        }

        // After "--" nothing is read as an option, whatever was pasted.
        list.AddRange(["--", request.Url.Trim()]);

        return list;
    }
}
