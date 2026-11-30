using System.IO.Compression;
using System.Text;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Exceptions;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Stores;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class ExportService(IApiClient clientApi, IFileSaver serviceFileSaver, ISettingService serviceSetting, ISyncService serviceSync, IMetadataStore storeMetadata) : IExportService
{
    private const int BufferSize = 81920;
    private const string ZipExtension = ".zip";
    private const string TempFilePrefix = "noxy-export-";

    // The text of a lyrics file is UTF-8 with no byte order mark, as the files the lyrics came from mostly are.
    private static readonly UTF8Encoding Utf8 = new(false);

    public async Task<BulkResult> ExportSongList(List<Guid> mediaFileIDList, IExportProgress? progress = null)
    {
        string pattern = await serviceSetting.GetSongExportPattern();

        // The song is opened as the server hands it out; the name comes from what the device knows of it.
        return await Export(mediaFileIDList, PresentationTexts.ExportSongsZipName, CompressionLevel.NoCompression, progress, async id =>
        {
            ResponseMediaFile? media = await storeMetadata.GetMediaFile(id);
            ApiFileResponse response = await clientApi.GetTaggedFile(id);

            return new ExportItem(ExportName.Resolve(pattern, media?.Title, media?.Artist, media?.Album, media?.ContentType.GetFileExtension() ?? string.Empty), response.Content, response);
        });
    }

    public async Task<BulkResult> ExportLyricsList(List<Guid> lyricsIDList, IExportProgress? progress = null)
    {
        string pattern = await serviceSetting.GetLyricsExportPattern();

        return await Export(lyricsIDList, PresentationTexts.ExportLyricsZipName, CompressionLevel.Optimal, progress, async id =>
        {
            ResponseLyricsSource source = await clientApi.GetLyricsSource(id);
            (string text, string extension) = LyricsExportText.Build(source);

            return new ExportItem(ExportName.Resolve(pattern, source.Title, source.Artist, source.Album, extension), new MemoryStream(Utf8.GetBytes(text)), null);
        });
    }

    private async Task<BulkResult> Export(List<Guid> idList, string zipName, CompressionLevel level, IExportProgress? progress, Func<Guid, Task<ExportItem>> open)
    {
        if (idList.Count == 0) return new(0, [], null);
        if (serviceSync.IsOffline) return new(0, [.. idList], PresentationTexts.ActionMessageOffline);

        return idList.Count == 1 ? await ExportOne(idList[0], open) : await ExportZip(idList, zipName + ZipExtension, level, progress ?? new NoExportProgress(), open);
    }

    // One file, saved under the name the pattern gives (a folder in the pattern is only for a zip).
    private async Task<BulkResult> ExportOne(Guid id, Func<Guid, Task<ExportItem>> open)
    {
        try
        {
            using ExportItem item = await open(id);
            string name = item.Path[(item.Path.LastIndexOf('/') + 1)..];

            return new(await serviceFileSaver.Save(name, item.Content) ? 1 : 0, [], null);
        }
        catch (Exception exception) when (IsExpected(exception) || exception is IOException)
        {
            return new(0, [id], MessageOf(exception));
        }
    }

    // The items go into a zip in a temporary file, which is deleted when it is closed, however that comes about; nothing but one item is ever in memory. Each item is read whole before its entry is made, so a read that fails leaves no half written entry behind.
    private async Task<BulkResult> ExportZip(List<Guid> idList, string zipName, CompressionLevel level, IExportProgress progress, Func<Guid, Task<ExportItem>> open)
    {
        using IExportProgressSession session = progress.Begin(idList.Count);
        List<Guid> failedList = [];
        string? message = null;
        int zippedCount = 0;

        try
        {
            await using FileStream file = new(Path.Combine(Path.GetTempPath(), $"{TempFilePrefix}{Guid.NewGuid():N}{ZipExtension}"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, BufferSize, FileOptions.DeleteOnClose);

            using (ZipArchive archive = new(file, ZipArchiveMode.Create, true))
            {
                ExportNameSet nameSet = new();
                for (int index = 0; index < idList.Count; index++)
                {
                    session.Token.ThrowIfCancellationRequested();

                    try
                    {
                        using ExportItem item = await open(idList[index]);
                        using MemoryStream content = new();
                        await item.Content.CopyToAsync(content, session.Token);

                        ZipArchiveEntry entry = archive.CreateEntry(nameSet.Add(item.Path), level);
                        await using Stream entryStream = entry.Open();
                        await entryStream.WriteAsync(content.GetBuffer().AsMemory(0, (int)content.Length), session.Token);
                        zippedCount++;
                    }
                    catch (Exception exception) when (!session.Token.IsCancellationRequested && (IsExpected(exception) || exception is IOException))
                    {
                        failedList.Add(idList[index]);
                        message ??= MessageOf(exception);
                    }

                    session.Report(index + 1);
                }
            }

            // With nothing in it there is no zip to offer.
            if (zippedCount == 0) return new(0, failedList, message);

            file.Position = 0;
            bool isSaved = await serviceFileSaver.Save(zipName, file);

            return new(isSaved ? zippedCount : 0, failedList, message);
        }
        catch (OperationCanceledException) when (session.Token.IsCancellationRequested)
        {
            return new(0, [], null);
        }
        catch (IOException exception)
        {
            // The temporary file itself could not be written or read: every item is lost to the user.
            return new(0, [.. idList], MessageOf(exception));
        }
    }

    // What a call to the server can throw without it being a bug: its own answer, or no answer at all.
    private static bool IsExpected(Exception exception)
    {
        return exception is ApiException || exception.IsOfflineFailure;
    }

    private static string MessageOf(Exception exception)
    {
        return exception is IOException ? PresentationTexts.ActionMessageSaveFailed : exception.ToActionMessage(PresentationTexts.ActionMessageSaveFailed);
    }

    private sealed record ExportItem(string Path, Stream Content, IDisposable? Owner) : IDisposable
    {
        public void Dispose()
        {
            Content.Dispose();
            Owner?.Dispose();
        }
    }
}
