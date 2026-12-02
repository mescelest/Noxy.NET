using System.ComponentModel;
using Fluxor;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class SearchActionService : ISearchActionService
{
    private readonly IPlaybackControlService _serviceControl;
    private readonly IState<FeatureLibraryState> _stateLibrary;

    public SearchActionService(IPlaybackControlService serviceControl, IState<FeatureLibraryState> stateLibrary)
    {
        _serviceControl = serviceControl;
        _stateLibrary = stateLibrary;
    }

    public async Task<bool> Perform(SearchItem item, SearchActionEnum action)
    {
        switch (action)
        {
            case SearchActionEnum.Open:
                return true;
            case SearchActionEnum.Play:
                return await Play(item);
            case SearchActionEnum.Queue:
                if (item.Kind != SearchItemKindEnum.Song) return false;

                await _serviceControl.AddToQueue(item.ID);
                return true;
            default:
                throw new InvalidEnumArgumentException(nameof(action), (int)action, typeof(SearchActionEnum));
        }
    }

    // A song starts the Library queue at that song, as a double-click on a row does; an artist or an album starts at its first song in title order.
    private async Task<bool> Play(SearchItem item)
    {
        switch (item.Kind)
        {
            case SearchItemKindEnum.Song:
                await _serviceControl.StartLibrary(item.ID, LibrarySortEnum.Title, false, string.Empty);
                return true;
            case SearchItemKindEnum.Playlist:
                await _serviceControl.StartPlaylist(item.ID);
                return true;
            case SearchItemKindEnum.Artist:
                return await PlayMetadata(QueueSourceKindEnum.Artist, item.ID, _stateLibrary.Value.MediaList.FilterByMetadata(item.ID, null, null));
            case SearchItemKindEnum.Album:
                return await PlayMetadata(QueueSourceKindEnum.Album, item.ID, _stateLibrary.Value.MediaList.FilterByMetadata(null, item.ID, null));
            default:
                throw new InvalidEnumArgumentException(nameof(item), (int)item.Kind, typeof(SearchItemKindEnum));
        }
    }

    private async Task<bool> PlayMetadata(QueueSourceKindEnum kind, Guid metadataID, List<ResponseMediaFile> mediaFileList)
    {
        ResponseMediaFile? first = mediaFileList.Sort(LibrarySortEnum.Title, false).FirstOrDefault();
        if (first is null) return false;

        await _serviceControl.StartMetadata(kind, metadataID, first.ID, LibrarySortEnum.Title, false, string.Empty);
        return true;
    }
}
