namespace Noxy.NET.MediaPlayer.Domain.Enums;

public enum LyricsUploadOutcomeEnum
{
    // A new set of lyrics was stored.
    Created,

    // The user already has lyrics with the same title, album and artist; nothing was changed.
    Duplicate,

    // The user had lyrics with the same title, album and artist, and the upload was sent to replace them: their text, names and timed flag are the new file's, their ID and couplings are as they were.
    Replaced,

    // The file held nothing but blanks.
    Empty
}
