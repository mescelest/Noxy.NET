using Noxy.NET.MusicTool.Models;
using TagLib;
using TagLib.Id3v2;
using File = TagLib.File;
using Tag = TagLib.Id3v2.Tag;

namespace Noxy.NET.MusicTool.Services;

public static class SongTagWriter
{
    // Only ID3v2.4 holds several values in one frame: older versions would join them with a slash, which a name such as AC/DC contains.
    private const byte Id3V2VersionWithValueLists = 4;

    private static readonly ByteVector FrameGenre = "TCON";

    public static void Write(string pathFile, SongMetadata song, string? pathCover)
    {
        using File file = File.Create(pathFile);
        Tag id3 = (Tag)file.GetTag(TagTypes.Id3v2, true);
        id3.Version = Id3V2VersionWithValueLists;

        file.Tag.Title = song.Title;
        file.Tag.Performers = [.. song.ArtistList];
        file.Tag.Album = song.Album;
        file.Tag.Year = (uint)Math.Max(0, song.Year ?? 0);
        file.Tag.Track = (uint)Math.Max(0, song.TrackNumber ?? 0);
        file.Tag.Genres = [.. song.GenreList];

        // TagLib turns a name from the ID3v1 list ("Rock") into its number ("17"), which other apps may show as the number: the frame is written as the names.
        if (song.GenreList.Count > 0) TextInformationFrame.Get(id3, FrameGenre, true).Text = [.. song.GenreList];

        if (pathCover is not null) file.Tag.Pictures = [new Picture(new ByteVector(System.IO.File.ReadAllBytes(pathCover))) { Type = PictureType.FrontCover, MimeType = "image/jpeg" }];

        file.Save();
    }
}
