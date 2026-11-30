namespace Noxy.NET.MediaPlayer.Domain.Exceptions;

// Other lyrics of the user have the title, album and artist a save would give these. Two sets cannot share them; the save can replace the other set.
public class LyricsKeyInUseException() : Exception("Other lyrics with this title, album and artist already exist.");
