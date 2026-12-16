using System.ComponentModel;
using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.Shared.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What the page of an artist, an album or a genre shows and what the user did on it: the songs of the item, after the search and the sort, and the ticks. It is the page's own and forgotten when the page is left: none of it changes the item.
public sealed class MetadataFileList(MetadataKindEnum kind, Guid id)
{
    private List<ResponseMediaFile>? _librarySource;
    private List<ResponseMediaFile> _allList = [];

    public MetadataKindEnum Kind { get; } = kind;
    public Guid ID { get; } = id;

    public string Search { get; private set; } = string.Empty;
    public LibrarySortEnum Sort { get; private set; } = LibrarySortEnum.Title;
    public bool Descending { get; private set; }
    public RowSelection Selection { get; private set; } = RowSelection.Empty;

    // The songs shown, in the order shown: for an album its discs by track, for the others the sort.
    public List<ResponseMediaFile> ShownList { get; private set; } = [];

    // The songs of the item, whatever the search.
    public int TotalCount => _allList.Count;

    // An album has its own order (its discs, by track), so its columns do not sort.
    public bool IsSortable => Kind != MetadataKindEnum.Album;
    public LibrarySortEnum? SortShown => IsSortable ? Sort : null;

    public List<Guid> ShownKeyList => [.. ShownList.Select(x => x.ID)];
    public bool IsAllSelected => Selection.IsAllSelected(ShownKeyList);
    public List<Guid> SelectedKeyList => Selection.OrderedKeyList(ShownKeyList);
    public int HiddenSelectedCount => Selection.HiddenCount(ShownKeyList);

    // The rows follow the library: they are worked out again when its list is another one (a song was added, changed or removed).
    public void Follow(List<ResponseMediaFile> library)
    {
        if (ReferenceEquals(_librarySource, library)) return;

        _librarySource = library;
        Rebuild();
    }

    public void ChangeSearch(string? search)
    {
        Search = search ?? string.Empty;
        Rebuild();
    }

    // A second click on the same column turns the direction round, as in the Library.
    public void ChangeSort(LibrarySortEnum column)
    {
        Descending = Sort == column && !Descending;
        Sort = column;
        Rebuild();
    }

    public void ToggleRow(Guid key) => Selection = Selection.Toggle(key);
    public void ToggleAllShown() => Selection = Selection.ToggleAll(ShownKeyList);
    public void ClearSelection() => Selection = Selection.Clear();

    // The headings of an album: a disc has one when the album has several (counted on the whole album, so a search does not take the heading from the disc that is left), the songs with no track number have one of their own. Each stands before the key of its first song. The texts are the caller's.
    public List<(Guid BeforeKey, string Text)> HeadingList(string discFormat, string otherText)
    {
        if (Kind != MetadataKindEnum.Album) return [];

        bool hasSeveralDiscs = _allList.ToAlbumSectionList().Count(x => x.Kind == AlbumSectionKindEnum.Disc) > 1;
        List<(Guid, string)> list = [];

        foreach (AlbumSection section in ShownList.ToAlbumSectionList())
        {
            Guid firstKey = section.FileList[0].ID;
            switch (section.Kind)
            {
                case AlbumSectionKindEnum.Disc:
                    if (hasSeveralDiscs) list.Add((firstKey, string.Format(discFormat, section.DiscNumber)));
                    break;
                case AlbumSectionKindEnum.Other:
                    list.Add((firstKey, otherText));
                    break;
                default:
                    throw new InvalidEnumArgumentException(nameof(section), (int)section.Kind, typeof(AlbumSectionKindEnum));
            }
        }

        return list;
    }

    private void Rebuild()
    {
        // By ID first, as the queue builds its list, so equal sort keys come in the same order on the page and in the queue.
        List<ResponseMediaFile> libraryList = (_librarySource ?? []).OrderBy(x => x.ID).ToList();
        _allList = Kind switch
        {
            MetadataKindEnum.Artist => libraryList.FilterByMetadata(ID, null, null),
            MetadataKindEnum.Album => libraryList.FilterByMetadata(null, ID, null),
            MetadataKindEnum.Genre => libraryList.FilterByMetadata(null, null, ID),
            _ => throw new InvalidEnumArgumentException(nameof(Kind), (int)Kind, typeof(MetadataKindEnum))
        };

        List<ResponseMediaFile> filteredList = _allList.Filter(Search);
        ShownList = Kind == MetadataKindEnum.Album ? filteredList.ToAlbumSectionList().Flatten() : filteredList.Sort(Sort, Descending);
        Selection = Selection.Keep(_allList.Select(x => x.ID));
    }
}
