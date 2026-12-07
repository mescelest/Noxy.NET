using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Extensions;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Extensions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyricsUpload(IUnitOfWorkFactory factoryUnitOfWork, IPublisher publisher, INameKeyService serviceNameKey, ICreditSplittingService serviceCreditSplitting, TimeProvider time) : ICommandHandler<CommandLyricsUpload, List<ResponseLyricsUpload>>
{
    private const int MaxNameLength = 255;
    private const string UntitledTitle = "Untitled lyrics";
    private const string ArtistTitleSeparator = " - ";

    public async ValueTask<List<ResponseLyricsUpload>> Handle(CommandLyricsUpload command, CancellationToken cancellationToken)
    {
        DateTime now = time.GetUtcNow().UtcDateTime;

        // Another request may create the same key first: the whole batch then runs again and finds it.
        List<ResponseLyricsUpload> resultList = await factoryUnitOfWork.RunWithKeyConflictRetry<List<ResponseLyricsUpload>>(async uow =>
        {
            HashSet<string> keySet = [];
            List<(LyricsUploadFile File, LyricsUploadOutcomeEnum Outcome, EntityLyrics? Lyrics)> outcomeList = [];

            foreach (LyricsUploadFile file in command.FileList)
            {
                (LyricsUploadOutcomeEnum outcome, EntityLyrics? lyrics) = await Add(uow, command.UserID, file, command.Replace, keySet, now, cancellationToken);
                outcomeList.Add((file, outcome, lyrics));
            }

            // The songs of every new set of lyrics are looked for once, not once for each file.
            Dictionary<string, Guid> lyricsIDByKey = outcomeList.Where(x => x.Outcome == LyricsUploadOutcomeEnum.Created).ToDictionary(x => x.Lyrics!.MatchKey, x => x.Lyrics!.ID);
            Dictionary<Guid, int> songCountMap = lyricsIDByKey.Count == 0 ? [] : await uow.Lyrics.CoupleSongListByKey(command.UserID, lyricsIDByKey, now, cancellationToken);

            // Replaced lyrics keep the songs they had.
            if (outcomeList.Any(x => x.Outcome == LyricsUploadOutcomeEnum.Replaced))
            {
                foreach (LyricsSummary summary in await uow.Lyrics.GetLyricsSummaryList(command.UserID, cancellationToken)) songCountMap.TryAdd(summary.Lyrics.ID, summary.SongCount);
            }

            await uow.Commit(cancellationToken);
            return
            [
                .. outcomeList.Select(x => new ResponseLyricsUpload
                {
                    FileName = x.File.FileName,
                    Outcome = x.Outcome,
                    Lyrics = x.Lyrics?.ToResponse(songCountMap.GetValueOrDefault(x.Lyrics.ID))
                })
            ];
        }, cancellationToken);

        await publisher.PublishSongsModifiedSince(factoryUnitOfWork, command.UserID, now, cancellationToken);
        return resultList;
    }

    // Stores one file as new lyrics, or as the new text of the lyrics with its key when the upload replaces, or says why it was not: nothing in it, or the user has lyrics with its key already and the upload does not replace (also from an earlier file of this request).
    private async Task<(LyricsUploadOutcomeEnum Outcome, EntityLyrics? Lyrics)> Add(IUnitOfWork uow, Guid userID, LyricsUploadFile file, bool replace, HashSet<string> keySet, DateTime now, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(file.Text)) return (LyricsUploadOutcomeEnum.Empty, null);

        LrcDocument document = LrcDocument.Parse(file.Text);
        (string title, string? artist) = NameOf(file.FileName, document);
        string? album = Cut(document.Album);

        // A song's key holds its first credited artist, so a credit such as "A feat. B" keys as "A", the same way the song upload splits it.
        string key = LyricsKey.Build(serviceNameKey, title, album, serviceCreditSplitting.Split(artist).FirstOrDefault());

        // A key seen earlier in this request is not in the database yet.
        if (!keySet.Add(key)) return (LyricsUploadOutcomeEnum.Duplicate, null);

        if (await uow.Lyrics.FindLyricsByKey(userID, key, cancellationToken) is { } existing)
        {
            if (!replace) return (LyricsUploadOutcomeEnum.Duplicate, null);

            // The key is the same, so the ID, the key and the couplings stay; what the user sees of the lyrics is the new file's.
            existing.Title = title;
            existing.Artist = artist;
            existing.Album = album;
            existing.Text = file.Text;
            existing.IsTimed = document.IsTimed;
            existing.TimeModified = now;
            uow.Lyrics.UpdateLyrics(existing);

            return (LyricsUploadOutcomeEnum.Replaced, existing);
        }

        EntityLyrics lyrics = new()
        {
            UserID = userID,
            Title = title,
            Artist = artist,
            Album = album,
            MatchKey = key,
            Text = file.Text,
            IsTimed = document.IsTimed,
            TimeModified = now
        };
        uow.Lyrics.AddLyrics(lyrics);

        return (LyricsUploadOutcomeEnum.Created, lyrics);
    }

    // The title from the [ti:] header, else the file name read as "Artist - Title", else the file name; the artist from the [ar:] header first. A file is never turned away for want of a title.
    private static (string Title, string? Artist) NameOf(string fileName, LrcDocument document)
    {
        string baseName = Path.GetFileNameWithoutExtension(fileName).Trim();

        string? nameArtist = null;
        string nameTitle = baseName;
        if (baseName.IndexOf(ArtistTitleSeparator, StringComparison.Ordinal) is > 0 and var index && baseName[(index + ArtistTitleSeparator.Length)..].Trim() is { Length: > 0 } rest)
        {
            nameArtist = baseName[..index].Trim();
            nameTitle = rest;
        }

        string title = Cut(document.Title) ?? Cut(nameTitle) ?? UntitledTitle;
        return (title, Cut(document.Artist) ?? Cut(nameArtist));
    }

    // Trimmed and cut to the column length, or null when nothing is left.
    private static string? Cut(string? value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? null : trimmed.Length <= MaxNameLength ? trimmed : trimmed[..MaxNameLength];
    }
}
