using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Extensions;
using Noxy.NET.MediaPlayer.Presentation.Models;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class AlbumSectionTest
{
    private static List<string> TitleOf(AlbumSection section) => [.. section.FileList.Select(x => x.Title)];

    [Fact]
    public void OneDisc_IsOneSection_InTrackOrder()
    {
        List<ResponseMediaFile> fileList =
        [
            MediaFileFactory.Create("c", trackNumber: 3),
            MediaFileFactory.Create("a", trackNumber: 1),
            MediaFileFactory.Create("b", trackNumber: 2)
        ];

        List<AlbumSection> sectionList = fileList.ToAlbumSectionList();

        AlbumSection section = Assert.Single(sectionList);
        Assert.Equal(AlbumSectionKindEnum.Disc, section.Kind);
        Assert.Equal(1, section.DiscNumber);
        Assert.Equal(["a", "b", "c"], TitleOf(section));
    }

    [Fact]
    public void TwoDiscs_AreTwoSections_InDiscOrder_ThenTrackOrder()
    {
        List<ResponseMediaFile> fileList =
        [
            MediaFileFactory.Create("d2t1", trackNumber: 1, discNumber: 2),
            MediaFileFactory.Create("d1t2", trackNumber: 2, discNumber: 1),
            MediaFileFactory.Create("d1t1", trackNumber: 1, discNumber: 1)
        ];

        List<AlbumSection> sectionList = fileList.ToAlbumSectionList();

        Assert.Equal(2, sectionList.Count);
        Assert.Equal(1, sectionList[0].DiscNumber);
        Assert.Equal(["d1t1", "d1t2"], TitleOf(sectionList[0]));
        Assert.Equal(2, sectionList[1].DiscNumber);
        Assert.Equal(["d2t1"], TitleOf(sectionList[1]));
    }

    [Fact]
    public void NoTrackNumber_GoesToOther_AfterTheDiscs_ByTitleThenID()
    {
        Guid lowID = Guid.Parse("00000000-0000-0000-0000-000000000001");
        Guid highID = Guid.Parse("00000000-0000-0000-0000-000000000002");
        List<ResponseMediaFile> fileList =
        [
            MediaFileFactory.Create("Zed", discNumber: 1),
            MediaFileFactory.Create("same", id: highID),
            MediaFileFactory.Create("same", id: lowID),
            MediaFileFactory.Create("alpha"),
            MediaFileFactory.Create("track", trackNumber: 1, discNumber: 1)
        ];

        List<AlbumSection> sectionList = fileList.ToAlbumSectionList();

        Assert.Equal(2, sectionList.Count);
        Assert.Equal(AlbumSectionKindEnum.Disc, sectionList[0].Kind);
        Assert.Equal(["track"], TitleOf(sectionList[0]));
        Assert.Equal(AlbumSectionKindEnum.Other, sectionList[1].Kind);
        Assert.Equal(0, sectionList[1].DiscNumber);
        Assert.Equal(["alpha", "same", "same", "Zed"], TitleOf(sectionList[1]));
        Assert.Equal([lowID, highID], sectionList[1].FileList.Where(x => x.Title == "same").Select(x => x.ID).ToList());
    }

    [Fact]
    public void NoTrackNumbersAtAll_IsOnlyOther()
    {
        List<ResponseMediaFile> fileList = [MediaFileFactory.Create("b"), MediaFileFactory.Create("a")];

        AlbumSection section = Assert.Single(fileList.ToAlbumSectionList());

        Assert.Equal(AlbumSectionKindEnum.Other, section.Kind);
        Assert.Equal(["a", "b"], TitleOf(section));
    }

    [Fact]
    public void EqualTrackNumbers_AreOrderedByTitleThenID()
    {
        Guid lowID = Guid.Parse("00000000-0000-0000-0000-000000000001");
        Guid highID = Guid.Parse("00000000-0000-0000-0000-000000000002");
        List<ResponseMediaFile> fileList =
        [
            MediaFileFactory.Create("same", trackNumber: 1, id: highID),
            MediaFileFactory.Create("same", trackNumber: 1, id: lowID),
            MediaFileFactory.Create("aaa", trackNumber: 1)
        ];

        AlbumSection section = Assert.Single(fileList.ToAlbumSectionList());

        Assert.Equal(["aaa", "same", "same"], TitleOf(section));
        Assert.Equal([lowID, highID], section.FileList.Where(x => x.Title == "same").Select(x => x.ID).ToList());
    }

    [Fact]
    public void Empty_GivesNoSections()
    {
        Assert.Empty(new List<ResponseMediaFile>().ToAlbumSectionList());
    }

    [Fact]
    public void Flatten_IsTheSectionsInOrder()
    {
        List<ResponseMediaFile> fileList =
        [
            MediaFileFactory.Create("other"),
            MediaFileFactory.Create("d2", trackNumber: 1, discNumber: 2),
            MediaFileFactory.Create("d1", trackNumber: 1, discNumber: 1)
        ];

        Assert.Equal(["d1", "d2", "other"], fileList.ToAlbumSectionList().Flatten().Select(x => x.Title).ToList());
    }
}
