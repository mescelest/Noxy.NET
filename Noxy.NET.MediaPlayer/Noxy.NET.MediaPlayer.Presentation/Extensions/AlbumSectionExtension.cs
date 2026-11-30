using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class AlbumSectionExtension
{
    // A song with a track number and no disc number is on the first disc.
    private const int DefaultDiscNumber = 1;

    extension(IEnumerable<ResponseMediaFile> fileList)
    {
        // The discs in order, each by track number, then the songs without a track number by title. The ID settles equal ones, so every device gets the same order. A section with no songs is not returned.
        public List<AlbumSection> ToAlbumSectionList()
        {
            List<ResponseMediaFile> allList = [.. fileList];
            List<AlbumSection> sectionList =
            [
                .. allList.Where(x => x.TrackNumber is not null)
                    .GroupBy(x => x.DiscNumber ?? DefaultDiscNumber)
                    .OrderBy(x => x.Key)
                    .Select(group => new AlbumSection(AlbumSectionKindEnum.Disc, group.Key,
                        [.. group.OrderBy(x => x.TrackNumber).ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.ID)]))
            ];

            List<ResponseMediaFile> otherList = [.. allList.Where(x => x.TrackNumber is null).OrderBy(x => x.Title, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.ID)];
            if (otherList.Count > 0) sectionList.Add(new(AlbumSectionKindEnum.Other, 0, otherList));

            return sectionList;
        }
    }

    extension(IEnumerable<AlbumSection> sectionList)
    {
        // The songs of the sections one after the other.
        public List<ResponseMediaFile> Flatten()
        {
            return [.. sectionList.SelectMany(x => x.FileList)];
        }
    }
}
