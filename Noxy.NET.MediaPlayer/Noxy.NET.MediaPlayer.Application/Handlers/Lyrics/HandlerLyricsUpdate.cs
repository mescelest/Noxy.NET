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

public class HandlerLyricsUpdate(IUnitOfWorkFactory factoryUnitOfWork, IPublisher publisher, INameKeyService serviceNameKey, ICreditSplittingService serviceCreditSplitting, TimeProvider time) : ICommandHandler<CommandLyricsUpdate, ResponseLyrics>
{
    public async ValueTask<ResponseLyrics> Handle(CommandLyricsUpdate command, CancellationToken cancellationToken)
    {
        string title = command.Title.Trim();
        string? artist = Blank(command.Artist);
        string? album = Blank(command.Album);

        DateTime now = time.GetUtcNow().UtcDateTime;

        // Another request may take the new key first: the whole save then runs again and finds it.
        ResponseLyrics response = await factoryUnitOfWork.RunWithKeyConflictRetry(async uow =>
        {
            EntityLyrics lyrics = await uow.Lyrics.FindLyrics(command.ID, command.UserID, cancellationToken) ?? throw new LyricsNotFoundException();

            // A song's key holds its first credited artist, so the key of these lyrics does too.
            string key = LyricsKey.Build(serviceNameKey, title, album, serviceCreditSplitting.Split(artist).FirstOrDefault());
            if (key != lyrics.MatchKey && await uow.Lyrics.FindLyricsByKey(command.UserID, key, cancellationToken) is { } other)
            {
                if (!command.ReplaceExisting) throw new LyricsKeyInUseException();

                // The other lyrics give way: their songs are these lyrics' now, and the key is free for them.
                await uow.Lyrics.MoveSongList(other.ID, lyrics.ID, now, cancellationToken);
                uow.Lyrics.RemoveLyrics(other);
            }

            lyrics.Title = title;
            lyrics.Artist = artist;
            lyrics.Album = album;
            lyrics.MatchKey = key;
            lyrics.Text = command.Text;
            lyrics.IsTimed = LrcDocument.Parse(command.Text).IsTimed;
            lyrics.TimeModified = now;
            uow.Lyrics.UpdateLyrics(lyrics);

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
