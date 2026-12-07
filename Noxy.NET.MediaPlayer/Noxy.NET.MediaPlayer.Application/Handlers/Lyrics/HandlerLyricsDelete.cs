using Mediator;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Extensions;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyricsDelete(IUnitOfWorkFactory factoryUnitOfWork, IPublisher publisher, TimeProvider time) : ICommandHandler<CommandLyricsDelete>
{
    public async ValueTask<Unit> Handle(CommandLyricsDelete command, CancellationToken cancellationToken)
    {
        await using IUnitOfWork uow = factoryUnitOfWork.Create();

        // All of them are looked up before anything changes, so one that is not found deletes nothing.
        List<EntityLyrics> lyricsList = [];
        foreach (Guid id in command.IDList.Distinct())
        {
            lyricsList.Add(await uow.Lyrics.FindLyrics(id, command.UserID, cancellationToken) ?? throw new LyricsNotFoundException());
        }

        DateTime now = time.GetUtcNow().UtcDateTime;
        foreach (EntityLyrics lyrics in lyricsList)
        {
            // The songs keep their file; they only lose the coupling, and a device holding the library is told by their modified time.
            await uow.Lyrics.UncoupleSongList(lyrics.ID, now, cancellationToken);
            uow.Lyrics.RemoveLyrics(lyrics);
        }

        await uow.Commit(cancellationToken);
        await publisher.PublishSongsModifiedSince(factoryUnitOfWork, command.UserID, now, cancellationToken);
        return Unit.Value;
    }
}
