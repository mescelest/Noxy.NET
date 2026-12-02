namespace Noxy.NET.MediaPlayer.Application.Enums;

// What storing an album picture came to. Only the album art service tells these apart.
internal enum AlbumArtStoreResultEnum
{
    Stored,
    NoAlbum,
    Kept,
    NotAnImage
}
