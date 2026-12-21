using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Extensions;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Extensions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

// Stores lyrics the user picked (from the online lookup) as a set of their own, like an upload does, and couples the song they were picked for.
public class HandlerLyricsCreate(IUnitOfWorkFactory factoryUnitOfWork, IPublisher publisher, INameKeyService serviceNameKey, ICreditSplittingService serviceCreditSplitting, TimeProvider time) : ICommandHandler<CommandLyricsCreate, ResponseLyrics>
{
    public async ValueTask<ResponseLyrics> Handle(CommandLyricsCreate command, CancellationToken cancellationToken)
    {
        string title = command.Title.Trim();
        string? artist = Blank(command.Artist);
        string? album = Blank(command.Album);

        DateTime now = time.GetUtcNow().UtcDateTime;
        bool isTimed = LrcDocument.Parse(command.Text).IsTimed;

        // Another request may take the key first: the whole request then runs again and finds it.
        ResponseLyrics response = await factoryUnitOfWork.RunWithKeyConflictRetry(async uow =>
        {
            // A song's key holds its first credited artist, so the key of these lyrics does too.
            string key = LyricsKey.Build(serviceNameKey, title, album, serviceCreditSplitting.Split(artist).FirstOrDefault());

            EntityLyrics lyrics;
            if (await uow.Lyrics.FindLyricsByKey(command.UserID, key, cancellationToken) is { } existing)
            {
                if (!command.Replace) throw new LyricsKeyInUseException();

                // The key is the same, so the ID and the couplings stay; what the user sees of the lyrics is the new text.
                existing.Title = title;
                existing.Artist = artist;
                existing.Album = album;
                existing.Text = command.Text;
                existing.IsTimed = isTimed;
                existing.TimeModified = now;
                uow.Lyrics.UpdateLyrics(existing);
                lyrics = existing;
            }
            else
            {
                lyrics = new()
                {
                    UserID = command.UserID,
                    Title = title,
                    Artist = artist,
                    Album = album,
                    MatchKey = key,
                    Text = command.Text,
                    IsTimed = isTimed,
                    TimeModified = now
                };
                uow.Lyrics.AddLyrics(lyrics);
                await uow.Lyrics.CoupleSongListByKey(command.UserID, new Dictionary<string, Guid> { [key] = lyrics.ID }, now, cancellationToken);
            }

            if (command.MediaFileID is { } mediaFileID) await uow.Lyrics.CoupleSong(command.UserID, lyrics.ID, mediaFileID, now, cancellationToken);

            await uow.Commit(cancellationToken);

            int songCount = (await uow.Lyrics.GetLyricsSummaryList(command.UserID, cancellationToken)).FirstOrDefault(x => x.Lyrics.ID == lyrics.ID)?.SongCount ?? 0;
            return lyrics.ToResponse(songCount);
        }, cancellationToken);

        await publisher.PublishSongsModifiedSince(factoryUnitOfWork, command.UserID, now, cancellationToken);
        return response;
    }

    // Trimmed, or none when nothing is left.
    private static string? Blank(string? value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? null : trimmed;
    }
}
