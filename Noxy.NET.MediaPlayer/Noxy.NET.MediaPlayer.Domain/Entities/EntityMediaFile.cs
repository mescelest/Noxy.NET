using Noxy.NET.MediaPlayer.Domain.Abstractions.Entities;

namespace Noxy.NET.MediaPlayer.Domain.Entities;

public class EntityMediaFile : BaseEntity
{
    public required string FilePath { get; set; }

    public required string ContentType { get; set; }
    public required long SizeBytes { get; set; }

    // SHA-256 of the file as lowercase hex.
    public required string ContentHash { get; set; }

    public DateTime TimeModified { get; set; } = DateTime.UtcNow;

    // The integrated loudness in LUFS, measured when the file was uploaded; null when it could not be measured.
    public double? LoudnessLufs { get; set; }

    // The lyrics coupled to the song, if any. Several songs may share one set of lyrics.
    public Guid? LyricsID { get; set; }

    public required Guid UserID { get; set; }

    public EntityMediaFileMetadata? Metadata { get; set; }

    public Guid? AlbumID { get; set; }

    // The album and the links are only loaded when a media file is read for a response. The links are in position order.
    public EntityAlbum? Album { get; set; }
    public List<EntityMediaFileArtist> ArtistLinkList { get; set; } = [];
    public List<EntityMediaFileGenre> GenreLinkList { get; set; } = [];
}
