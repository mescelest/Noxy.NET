using Mediator;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Queries.Media;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.MediaPlayer.Application.Handlers.Media;

public class HandlerGenreSuggestionList(IUnitOfWorkFactory factoryUnitOfWork, IOptions<ConfigGenreSource> configGenreSource, IGenreSourceService serviceGenreSource) : IQueryHandler<QueryGenreSuggestionList, List<string>>
{
    public async ValueTask<List<string>> Handle(QueryGenreSuggestionList query, CancellationToken cancellationToken)
    {
        EntityMediaFile mediaFile;
        await using (IUnitOfWork uow = factoryUnitOfWork.Create())
        {
            if (!configGenreSource.Value.IsAvailable || !(await uow.Admin.GetServerSetting(cancellationToken)).GenreSuggestionsEnabled) throw new ForbiddenException("Genre suggestions are turned off.");

            mediaFile = (await uow.Media.GetMediaFileListByID([query.MediaFileID], cancellationToken)).FirstOrDefault(x => x.UserID == query.UserID) ?? throw new MediaNotFoundException();
        }

        // Without a title and an artist there is nothing to tell one song from another by.
        string? title = mediaFile.Metadata?.Title;
        string? artist = mediaFile.ArtistLinkList.FirstOrDefault()?.Artist?.Name;
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist)) return [];

        // The lookup can take seconds, so no unit of work is held while it runs.
        return await serviceGenreSource.Find(title, artist, mediaFile.Album?.Title, cancellationToken) ?? throw new GenreSourceUnavailableException();
    }
}
