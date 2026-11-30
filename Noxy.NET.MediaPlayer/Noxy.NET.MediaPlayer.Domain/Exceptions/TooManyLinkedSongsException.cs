namespace Noxy.NET.MediaPlayer.Domain.Exceptions;

// More songs were asked to be coupled to one set of lyrics than the server allows.
public class TooManyLinkedSongsException(int limit) : Exception($"At most {limit} songs can be coupled to one set of lyrics.")
{
    public int Limit { get; } = limit;
}
