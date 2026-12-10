namespace Noxy.NET.MusicTool.Models;

public record DownloadRequest(string Url, string FolderSave, bool IsPlaylist, SongSelection Songs);
