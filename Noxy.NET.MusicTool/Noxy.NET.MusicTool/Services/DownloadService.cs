using Noxy.NET.MusicTool.Interfaces;
using Noxy.NET.MusicTool.Models;

namespace Noxy.NET.MusicTool.Services;

public class DownloadService(IToolRunner runner, string folderTools)
{
    public async Task Run(DownloadRequest request, Action<OutputLine> onLine, CancellationToken token)
    {
        if (!Directory.Exists(request.FolderSave))
        {
            onLine(new($"The save folder does not exist: {request.FolderSave}", true));
            return;
        }

        string folderRoot = Path.Combine(Path.GetTempPath(), "MusicTool");
        DeleteLeftovers(folderRoot, onLine);
        string folderTemp = Path.Combine(folderRoot, Guid.NewGuid().ToString("N"));
        List<OutputLine> errorList = [];

        try
        {
            Directory.CreateDirectory(folderTemp);
            int exitCode = await runner.Run(DownloadArguments.Build(request, folderTools, folderTemp), line =>
            {
                if (line.Text.StartsWith("ERROR:", StringComparison.Ordinal))
                {
                    lock (errorList) errorList.Add(line);
                }

                onLine(line);
            }, token);

            // In a playlist one song that fails makes the exit code 1, and the others are still good.
            int saved = exitCode == 0 || request.IsPlaylist ? SaveFinished(folderTemp, request.FolderSave, onLine) : 0;

            if (saved == 0) onLine(new("Nothing was saved.", true));
            else
            {
                onLine(new($"Done. Songs saved: {saved}", false));
                if (!request.IsPlaylist) return;

                foreach (OutputLine error in errorList) onLine(error);
            }
        }
        catch (OperationCanceledException)
        {
            onLine(new("Cancelled. Nothing was saved.", true));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            onLine(new($"The download failed: {e.Message}", true));
        }
        finally
        {
            Delete(folderTemp, onLine);
        }
    }

    public async Task UpdateTools(Action<OutputLine> onLine, CancellationToken token)
    {
        try
        {
            await runner.Run(["-U"], onLine, token);
        }
        catch (OperationCanceledException)
        {
            onLine(new("Cancelled.", true));
        }
    }

    private static int SaveFinished(string folderTemp, string folderSave, Action<OutputLine> onLine)
    {
        string fileFinished = Path.Combine(folderTemp, DownloadArguments.FileFinished);
        if (!File.Exists(fileFinished)) return 0;

        int saved = 0;
        foreach (string id in File.ReadAllLines(fileFinished).Select(line => line.Trim()).Where(line => line.Length > 0).Distinct())
        {
            try
            {
                string pathSong = Path.Combine(folderTemp, id + ".mp3");
                string pathCover = Path.Combine(folderTemp, id + ".jpg");
                SongMetadata song = SongMetadata.FromJson(File.ReadAllText(Path.Combine(folderTemp, id + ".info.json")));

                // Tagged before it is moved, so a file without tags never reaches the save folder.
                SongTagWriter.Write(pathSong, song, File.Exists(pathCover) ? pathCover : null);
                string target = SongFolder.Move(pathSong, folderSave, song.FileName);

                saved++;
                onLine(new($"Saved {Path.GetFileName(target)}", false));
            }
            catch (Exception e)
            {
                // Whatever is wrong with one song (the tagger throws its own kinds), the others are still saved.
                onLine(new($"Could not save {id}: {e.Message}", true));
            }
        }

        return saved;
    }

    // A run that was cut off by closing the app leaves its folder behind. Only old ones go: another window may be downloading right now.
    private static void DeleteLeftovers(string folderRoot, Action<OutputLine> onLine)
    {
        if (!Directory.Exists(folderRoot)) return;

        foreach (string folder in Directory.GetDirectories(folderRoot))
        {
            if (Directory.GetCreationTimeUtc(folder) < DateTime.UtcNow.AddDays(-1)) Delete(folder, onLine);
        }
    }

    private static void Delete(string folder, Action<OutputLine> onLine)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            onLine(new($"Could not remove the temporary folder {folder}: {e.Message}", false));
        }
    }
}
