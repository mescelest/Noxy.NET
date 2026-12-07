using Fluxor;
using Noxy.NET.MediaPlayer.Domain.Responses.Metadata;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Features.Library;
using Noxy.NET.MediaPlayer.Presentation.Features.MetadataList;
using Noxy.NET.MediaPlayer.Presentation.Features.PlaylistList;
using Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Services;

public class SearchService : ISearchService
{
    private readonly IState<FeatureLibraryState> _stateLibrary;
    private readonly IState<FeatureMetadataListState> _stateMetadata;
    private readonly IState<FeaturePlaylistListState> _statePlaylist;

    public SearchService(IState<FeatureLibraryState> stateLibrary, IState<FeatureMetadataListState> stateMetadata, IState<FeaturePlaylistListState> statePlaylist)
    {
        _stateLibrary = stateLibrary;
        _stateMetadata = stateMetadata;
        _statePlaylist = statePlaylist;
    }

    public SearchResult Search(string? query, int? limitPerGroup)
    {
        SearchQuery parsed = SearchQuery.Parse(query);
        if (parsed.IsBlank) return SearchResult.Empty;

        Dictionary<Guid, string> artistNameMap = _stateMetadata.Value.ArtistList.ToDictionary(x => x.ID, x => x.Name);

        List<SearchItem> songList = Match(parsed, limitPerGroup, _stateLibrary.Value.MediaList.Select(x => new SearchItem(SearchItemKindEnum.Song, x.ID, x.Title, x.Artist?.ToNameText(), x.AlbumID)));
        List<SearchItem> artistList = Match(parsed, limitPerGroup, _stateMetadata.Value.ArtistList.Select(x => new SearchItem(SearchItemKindEnum.Artist, x.ID, x.Name, null)));
        List<SearchItem> albumList = Match(parsed, limitPerGroup, _stateMetadata.Value.AlbumList.Select(x => new SearchItem(SearchItemKindEnum.Album, x.ID, x.Title, ArtistNames(x, artistNameMap), x.ID)));
        List<SearchItem> playlistList = Match(parsed, limitPerGroup, _statePlaylist.Value.PlaylistList.Select(x => new SearchItem(SearchItemKindEnum.Playlist, x.ID, x.Name, null)));

        return new(songList, artistList, albumList, playlistList);
    }

    // The artist names of an album, left out when the artist is not held.
    private static string? ArtistNames(ResponseAlbum album, Dictionary<Guid, string> artistNameMap)
    {
        List<string> nameList = [.. album.ArtistIDList.Where(artistNameMap.ContainsKey).Select(x => artistNameMap[x])];

        return nameList.Count == 0 ? null : nameList.ToNameText();
    }

    // The items that match, best rank first and by name within a rank, cut to the limit.
    private static List<SearchItem> Match(SearchQuery query, int? limit, IEnumerable<SearchItem> itemList)
    {
        IEnumerable<SearchItem> sorted = itemList
            .Select(item => (Item: item, Rank: query.Rank(item.Name, item.Detail)))
            .Where(x => x.Rank is not null)
            .OrderBy(x => x.Rank)
            .ThenBy(x => x.Item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.Item);

        return [.. limit is null ? sorted : sorted.Take(limit.Value)];
    }
}
