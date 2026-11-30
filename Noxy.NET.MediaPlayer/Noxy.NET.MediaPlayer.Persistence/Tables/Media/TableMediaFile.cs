using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Persistence.Abstractions.Tables;
using Noxy.NET.MediaPlayer.Persistence.Tables.Authentication;
using Noxy.NET.MediaPlayer.Persistence.Tables.Lyrics;
using Noxy.NET.MediaPlayer.Persistence.Tables.Metadata;

namespace Noxy.NET.MediaPlayer.Persistence.Tables.Media;

[Table("MediaFile")]
[Index(nameof(FilePath), IsUnique = true)]
[Index(nameof(UserID))]
public class TableMediaFile : BaseTable
{
    [Required]
    [MaxLength(512)]
    public required string FilePath { get; set; }

    [Required]
    [MaxLength(127)]
    public required string ContentType { get; set; }

    [Required]
    public required long SizeBytes { get; set; }

    [Required]
    [MaxLength(64)]
    public required string ContentHash { get; set; }

    [Required]
    public DateTime TimeModified { get; set; }

    public double? LoudnessLufs { get; set; }

    public Guid? LyricsID { get; set; }

    [ForeignKey(nameof(LyricsID))]
    public TableLyrics? Lyrics { get; set; }

    [Required]
    public Guid UserID { get; set; }

    [ForeignKey(nameof(UserID))]
    public TableUser? User { get; set; }

    public TableMediaFileMetadata? Metadata { get; set; }

    public Guid? AlbumID { get; set; }

    [ForeignKey(nameof(AlbumID))]
    public TableAlbum? Album { get; set; }

    public List<TableMediaFileArtist> ArtistLinkList { get; set; } = [];
    public List<TableMediaFileGenre> GenreLinkList { get; set; } = [];
}
