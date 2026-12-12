namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface IGenreSourceService
{
    // The genre names of the song, the most agreed on first. Empty when the source knows none; null when it could not be asked.
    Task<List<string>?> Find(string title, string artist, string? album, CancellationToken cancellationToken = default);
}
