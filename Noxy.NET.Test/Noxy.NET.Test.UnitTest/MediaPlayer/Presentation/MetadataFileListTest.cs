using Noxy.NET.MediaPlayer.Domain.Enums;
using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class MetadataFileListTest
{
    private static readonly Guid Item = Guid.CreateVersion7();

    [Fact]
    public void Follow_ShowsOnlyTheSongsOfTheItem_OfTheKind()
    {
        ResponseMediaFile mine = MediaFileFactory.Create(title: "Mine", artistIDList: [Item]);
        ResponseMediaFile other = MediaFileFactory.Create(title: "Other", artistIDList: [Guid.CreateVersion7()]);
        ResponseMediaFile sameIDOtherKind = MediaFileFactory.Create(title: "Genre", genreIDList: [Item]);
        MetadataFileList list = new(MetadataKindEnum.Artist, Item);

        list.Follow([other, mine, sameIDOtherKind]);

        Assert.Equal([mine], list.ShownList);
        Assert.Equal(1, list.TotalCount);
    }

    [Fact]
    public void ChangeSearch_NarrowsTheShownList_ButNotTheTotal()
    {
        ResponseMediaFile first = MediaFileFactory.Create(title: "Alpha", genreIDList: [Item]);
        ResponseMediaFile second = MediaFileFactory.Create(title: "Beta", genreIDList: [Item]);
        MetadataFileList list = new(MetadataKindEnum.Genre, Item);
        list.Follow([first, second]);

        list.ChangeSearch("bet");

        Assert.Equal([second], list.ShownList);
        Assert.Equal(2, list.TotalCount);
    }

    [Fact]
    public void ChangeSort_ASecondClickOnTheSameColumn_TurnsTheDirectionRound()
    {
        ResponseMediaFile a = MediaFileFactory.Create(title: "A", artistIDList: [Item]);
        ResponseMediaFile b = MediaFileFactory.Create(title: "B", artistIDList: [Item]);
        MetadataFileList list = new(MetadataKindEnum.Artist, Item);
        list.Follow([b, a]);
        Assert.Equal([a, b], list.ShownList);

        list.ChangeSort(LibrarySortEnum.Title);
        Assert.True(list.Descending);
        Assert.Equal([b, a], list.ShownList);

        list.ChangeSort(LibrarySortEnum.Title);
        Assert.False(list.Descending);
    }

    [Fact]
    public void Follow_WithTheSameLibraryList_DoesNotBuildAgain()
    {
        List<ResponseMediaFile> library = [MediaFileFactory.Create(artistIDList: [Item])];
        MetadataFileList list = new(MetadataKindEnum.Artist, Item);
        list.Follow(library);
        List<ResponseMediaFile> built = list.ShownList;

        list.Follow(library);

        Assert.Same(built, list.ShownList);
    }

    [Fact]
    public void Follow_DropsFromTheSelection_WhatTheItemNoLongerHas()
    {
        ResponseMediaFile kept = MediaFileFactory.Create(artistIDList: [Item]);
        ResponseMediaFile gone = MediaFileFactory.Create(artistIDList: [Item]);
        MetadataFileList list = new(MetadataKindEnum.Artist, Item);
        list.Follow([kept, gone]);
        list.ToggleRow(kept.ID);
        list.ToggleRow(gone.ID);

        list.Follow([kept]);

        Assert.Equal([kept.ID], list.Selection.KeySet);
    }

    [Fact]
    public void ToggleAllShown_TicksWhatTheSearchShows_AndTheCountsSeparateWhatItHides()
    {
        ResponseMediaFile first = MediaFileFactory.Create(title: "Alpha", artistIDList: [Item]);
        ResponseMediaFile second = MediaFileFactory.Create(title: "Beta", artistIDList: [Item]);
        MetadataFileList list = new(MetadataKindEnum.Artist, Item);
        list.Follow([first, second]);
        list.ToggleAllShown();
        Assert.True(list.IsAllSelected);

        list.ChangeSearch("alp");

        // What the search hides stays ticked and comes after what it shows.
        Assert.Equal([first.ID, second.ID], list.SelectedKeyList);
        Assert.Equal(1, list.HiddenSelectedCount);
    }

    [Fact]
    public void Album_IsNotSortable_AndListsTheDiscsThenTheOthers()
    {
        ResponseMediaFile disc2 = MediaFileFactory.Create(title: "D2", albumID: Item, trackNumber: 1, discNumber: 2);
        ResponseMediaFile disc1Track2 = MediaFileFactory.Create(title: "D1T2", albumID: Item, trackNumber: 2, discNumber: 1);
        ResponseMediaFile disc1Track1 = MediaFileFactory.Create(title: "D1T1", albumID: Item, trackNumber: 1, discNumber: 1);
        ResponseMediaFile noTrack = MediaFileFactory.Create(title: "None", albumID: Item);
        MetadataFileList list = new(MetadataKindEnum.Album, Item);

        list.Follow([noTrack, disc2, disc1Track2, disc1Track1]);

        Assert.False(list.IsSortable);
        Assert.Equal([disc1Track1, disc1Track2, disc2, noTrack], list.ShownList);
        Assert.Equal([(disc1Track1.ID, "Disc 1"), (disc2.ID, "Disc 2"), (noTrack.ID, "Other")], list.HeadingList("Disc {0}", "Other"));
    }

    [Fact]
    public void Album_WithOneDisc_HasNoDiscHeading_EvenWhenASearchLeavesOneDisc()
    {
        ResponseMediaFile disc1 = MediaFileFactory.Create(title: "A", albumID: Item, trackNumber: 1, discNumber: 1);
        ResponseMediaFile disc2 = MediaFileFactory.Create(title: "B", albumID: Item, trackNumber: 1, discNumber: 2);
        MetadataFileList list = new(MetadataKindEnum.Album, Item);
        list.Follow([disc1, disc2]);

        list.ChangeSearch("B");

        // The discs are told from the whole album: the heading of the disc that is left stays.
        Assert.Equal([(disc2.ID, "Disc 2")], list.HeadingList("Disc {0}", "Other"));
    }

    [Fact]
    public void NonAlbum_HasNoHeadings_AndShowsItsSort()
    {
        MetadataFileList list = new(MetadataKindEnum.Genre, Item);
        list.Follow([MediaFileFactory.Create(genreIDList: [Item])]);

        Assert.Empty(list.HeadingList("Disc {0}", "Other"));
        Assert.Equal(LibrarySortEnum.Title, list.SortShown);
    }
}
