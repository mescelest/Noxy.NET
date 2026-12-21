using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Declarations;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Services;

// Lyrics matches from LRCLIB: timed (LRC) text when it has it, plain text otherwise.
public class LrclibLyricsSourceService(HttpClient client, IOptions<ConfigLyricsSource> configLyricsSource, ILogger<LrclibLyricsSourceService> logger) : ILyricsSourceService
{
    private const int MaxNameLength = 255;

    // LRCLIB is reported to refuse parallel requests, so every search of the server goes through here one at a time.
    private readonly SemaphoreSlim _gate = new(1, 1);

    private ConfigLyricsSource Config => configLyricsSource.Value;

    public async Task<List<ResponseLyricsLookup>?> Search(string? title, string? artist, string? album, CancellationToken cancellationToken = default)
    {
        string? path = PathOf(title, artist, album);
        if (path is null) return [];

        List<LrclibTrack> trackList;
        try
        {
            trackList = await Get(path, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning(exception, "LRCLIB could not be asked for lyrics.");
            return null;
        }

        // The sort is stable, so the order LRCLIB gave holds inside each group.
        return [.. trackList.Select(ToLookup).OfType<ResponseLyricsLookup>().OrderByDescending(x => x.IsTimed).Take(Config.MaxCount)];
    }

    // The search with the terms that are given: by track name (with the artist and album when there are some), or by the artist alone as a free query. Null when there is nothing to search for.
    private static string? PathOf(string? title, string? artist, string? album)
    {
        string? trackName = Blank(title);
        string? artistName = Blank(artist);
        if (trackName is null) return artistName is null ? null : $"search?q={Uri.EscapeDataString(artistName)}";

        string path = $"search?track_name={Uri.EscapeDataString(trackName)}";
        if (artistName is not null) path += $"&artist_name={Uri.EscapeDataString(artistName)}";
        if (Blank(album) is { } albumName) path += $"&album_name={Uri.EscapeDataString(albumName)}";

        return path;
    }

    private async Task<List<LrclibTrack>> Get(string path, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            using HttpRequestMessage request = new(HttpMethod.Get, new Uri(new Uri(Config.BaseUrl), path));
            string contact = Config.Contact.Trim();
            request.Headers.TryAddWithoutValidation("User-Agent", contact.Length == 0 ? "Noxy.NET.MediaPlayer/1.0" : $"Noxy.NET.MediaPlayer/1.0 ({contact})");
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<List<LrclibTrack>>(cancellationToken) ?? throw new JsonException("The answer was empty.");
        }
        finally
        {
            _gate.Release();
        }
    }

    // A match without a title, without text, or whose text is more than the server keeps is not offered.
    private static ResponseLyricsLookup? ToLookup(LrclibTrack track)
    {
        if (track.Instrumental || Cut(track.TrackName) is not { } title) return null;

        bool isTimed = !string.IsNullOrWhiteSpace(track.SyncedLyrics);
        string? text = isTimed ? track.SyncedLyrics : track.PlainLyrics;
        if (string.IsNullOrWhiteSpace(text) || text.Length > LyricsLimit.MaxTextLength) return null;

        return new()
        {
            Title = title,
            Artist = Cut(track.ArtistName),
            Album = Cut(track.AlbumName),
            DurationSeconds = (int)Math.Round(track.Duration ?? 0),
            IsTimed = isTimed,
            Text = text
        };
    }

    private static string? Blank(string? value)
    {
        string trimmed = value?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? null : trimmed;
    }

    // Trimmed and cut to the length of the name columns, or null when nothing is left.
    private static string? Cut(string? value)
    {
        string? trimmed = Blank(value);

        return trimmed is null || trimmed.Length <= MaxNameLength ? trimmed : trimmed[..MaxNameLength];
    }
}
