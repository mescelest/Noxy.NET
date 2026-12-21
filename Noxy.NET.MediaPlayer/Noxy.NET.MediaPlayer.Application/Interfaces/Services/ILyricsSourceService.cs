using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Services;

public interface ILyricsSourceService
{
    // The matches for the terms, synced ones first. Empty when the source knows none (or there is nothing to search for); null when it could not be asked.
    Task<List<ResponseLyricsLookup>?> Search(string? title, string? artist, string? album, CancellationToken cancellationToken = default);
}
