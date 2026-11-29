using Fluxor;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Features.Library;

[FeatureState]
public record FeatureLibraryState
{
    public List<ResponseMediaFile> MediaList { get; init; } = [];
    public Dictionary<Guid, FileSyncStateEnum> StateMap { get; init; } = [];

    // The held media files whose tags were checked and differ from their metadata.
    public HashSet<Guid> OutdatedSet { get; init; } = [];

    public string Search { get; init; } = string.Empty;
    public LibrarySortEnum Sort { get; init; } = LibrarySortEnum.Title;
    public bool Descending { get; init; }
    public RowSelection Selection { get; init; } = RowSelection.Empty;

    // The media files that match the search, in the sort order: what the page shows.
    public List<ResponseMediaFile> VisibleList { get; init; } = [];

    // The ticked media files in the order of the page, the ones a search hides after them: what an action on the selection works through.
    public List<Guid> SelectedIDList => Selection.OrderedKeyList(VisibleIDList);

    public int HiddenSelectedCount => Selection.HiddenCount(VisibleIDList);

    public bool AllVisibleSelected => Selection.IsAllSelected(VisibleIDList);

    // The shown rows are the visible media files.
    public List<Guid> VisibleIDList => [.. VisibleList.Select(x => x.ID)];
}
