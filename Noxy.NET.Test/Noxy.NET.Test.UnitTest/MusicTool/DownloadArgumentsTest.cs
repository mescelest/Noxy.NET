using Noxy.NET.MusicTool.Models;
using Noxy.NET.MusicTool.Services;

namespace Noxy.NET.Test.MusicTool;

public class DownloadArgumentsTest
{
    private static IReadOnlyList<string> Build(bool isPlaylist, string songs = "", string url = "https://x.test/watch?v=a&list=b")
    {
        Assert.True(SongSelection.TryParse(songs, out SongSelection? selection));
        return DownloadArguments.Build(new(url, @"D:\Music", isPlaylist, selection), @"C:\Tools", @"C:\Temp\run");
    }

    [Fact]
    public void Build_Single()
    {
        Assert.Equal(
        [
            "--ignore-config", "--newline", "--encoding", "utf-8",
            "-x", "--audio-format", "mp3",
            "--write-info-json", "--write-thumbnail", "--convert-thumbnails", "jpg", "--no-write-playlist-metafiles",
            "--js-runtimes", @"deno:C:\Tools\deno.exe",
            "-o", @"C:\Temp\run\%(id)s.%(ext)s",
            "--no-simulate", "--print-to-file", "after_move:%(id)s", @"C:\Temp\run\finished.txt",
            "--no-playlist",
            "--", "https://x.test/watch?v=a&list=b"
        ], Build(false, "1,2"));
    }

    [Fact]
    public void Build_PlaylistWithSongs()
    {
        IReadOnlyList<string> list = Build(true, "1, 3-4");
        Assert.Equal(["--yes-playlist", "--ignore-errors", "--playlist-items", "1,3-4", "--", "https://x.test/watch?v=a&list=b"], list.TakeLast(6));
        Assert.DoesNotContain("--no-playlist", list);
    }

    [Fact]
    public void Build_PlaylistAllSongs() => Assert.DoesNotContain("--playlist-items", Build(true));

    [Fact]
    public void Build_UrlThatLooksLikeAnOption() => Assert.Equal(["--", "--exec=calc"], Build(false, url: "  --exec=calc ").TakeLast(2));
}
