using Mediator;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Commands.Lyrics;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Extensions;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Domain.Extensions;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Lyrics;

public class HandlerLyricsLinkSongs(IUnitOfWorkFactory factoryUnitOfWork, IPublisher publisher, IOptions<ConfigLyrics> configLyrics, TimeProvider time) : ICommandHandler<CommandLyricsLinkSongs, ResponseLyrics>
{
    public async ValueTask<ResponseLyrics> Handle(CommandLyricsLinkSongs command, CancellationToken cancellationToken)
    {
        // The same song listed twice is one song.
        List<Guid> idList = [.. command.MediaFileIDList.Distinct()];
        if (idList.Count > configLyrics.Value.MaxLinkedSongs) throw new TooManyLinkedSongsException(configLyrics.Value.MaxLinkedSongs);

        // A song deleted while this runs makes the commit refuse; the second run then finds it gone and says so.
        DateTime now = time.GetUtcNow().UtcDateTime;
        ResponseLyrics response = await factoryUnitOfWork.RunWithKeyConflictRetry(async uow =>
        {
            EntityLyrics lyrics = await uow.Lyrics.FindLyrics(command.ID, command.UserID, cancellationToken) ?? throw new LyricsNotFoundException();

            int songCount = await uow.Lyrics.SetSongList(command.UserID, lyrics.ID, idList, now, cancellationToken);
            await uow.Commit(cancellationToken);

            return lyrics.ToResponse(songCount);
        }, cancellationToken);

        await publisher.PublishSongsModifiedSince(factoryUnitOfWork, command.UserID, now, cancellationToken);
        return response;
    }
}
