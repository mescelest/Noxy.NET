using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noxy.NET.MediaPlayer.Application.Configurations;
using Noxy.NET.MediaPlayer.Application.Interfaces.Services;
using Noxy.NET.MediaPlayer.Application.Models.Genres;

namespace Noxy.NET.MediaPlayer.Application.Services;

// A song's genres from MusicBrainz: the recording's own, else those of its release group, else those of its artist.
public class MusicBrainzGenreSourceService(HttpClient client, IOptions<ConfigGenreSource> configGenreSource, TimeProvider time, ILogger<MusicBrainzGenreSourceService> logger) : IGenreSourceService
{
    private const int SearchLimit = 5;
    private const int MaxCacheCount = 1000;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Lock _lock = new();
    private readonly Dictionary<(string Title, string Artist, string Album), (DateTimeOffset Expires, List<string> NameList)> _cache = [];
    private DateTimeOffset _nextRequest = DateTimeOffset.MinValue;

    private ConfigGenreSource Config => configGenreSource.Value;

    public async Task<List<string>?> Find(string title, string artist, string? album, CancellationToken cancellationToken = default)
    {
        if (!Config.IsAvailable) return null;

        (string, string, string) key = (title.ToLowerInvariant(), artist.ToLowerInvariant(), album?.ToLowerInvariant() ?? string.Empty);
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out (DateTimeOffset Expires, List<string> NameList) held) && held.Expires > time.GetUtcNow()) return [.. held.NameList];
        }

        List<string> nameList;
        try
        {
            nameList = await LookUp(title, artist, album, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning(exception, "MusicBrainz could not be asked for genres.");
            return null;
        }

        lock (_lock)
        {
            if (_cache.Count >= MaxCacheCount) _cache.Clear();
            _cache[key] = (time.GetUtcNow().AddHours(Config.CacheHours), nameList);
        }

        return [.. nameList];
    }

    private async Task<List<string>> LookUp(string title, string artist, string? album, CancellationToken cancellationToken)
    {
        string query = Uri.EscapeDataString($"recording:\"{Escape(title)}\" AND artist:\"{Escape(artist)}\"");
        MusicBrainzSearch search = await Get<MusicBrainzSearch>($"recording?query={query}&limit={SearchLimit}&fmt=json", cancellationToken);

        MusicBrainzRecording? match = search.Recordings?.Where(x => x.Score >= Config.MinimumScore).OrderByDescending(x => x.Score).FirstOrDefault();
        if (match is null) return [];

        List<string> nameList = await GetNameList("recording", match.ID, cancellationToken);
        if (nameList.Count > 0) return nameList;

        List<MusicBrainzReference> groupList = [.. (match.Releases ?? []).Select(x => x.ReleaseGroup).OfType<MusicBrainzReference>()];
        MusicBrainzReference? group = groupList.FirstOrDefault(x => string.Equals(x.Title, album, StringComparison.OrdinalIgnoreCase)) ?? groupList.FirstOrDefault();
        if (group is not null) nameList = await GetNameList("release-group", group.ID, cancellationToken);
        if (nameList.Count > 0) return nameList;

        MusicBrainzReference? credited = match.ArtistCredit?.FirstOrDefault()?.Artist;
        return credited is null ? [] : await GetNameList("artist", credited.ID, cancellationToken);
    }

    private async Task<List<string>> GetNameList(string kind, string id, CancellationToken cancellationToken)
    {
        MusicBrainzEntity entity = await Get<MusicBrainzEntity>($"{kind}/{Uri.EscapeDataString(id)}?inc=genres&fmt=json", cancellationToken);

        return [.. (entity.Genres ?? []).Where(x => x.Count > 0).OrderByDescending(x => x.Count).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Take(Config.MaxCount).Select(x => x.Name)];
    }

    // Every request of the server goes through here, one at a time and spaced out.
    private async Task<T> Get<T>(string path, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            TimeSpan wait = _nextRequest - time.GetUtcNow();
            if (wait > TimeSpan.Zero) await Task.Delay(wait, time, cancellationToken);

            _nextRequest = time.GetUtcNow().AddMilliseconds(Config.RequestSpacingMilliseconds);

            using HttpRequestMessage request = new(HttpMethod.Get, new Uri(new Uri(Config.BaseUrl), path));
            request.Headers.TryAddWithoutValidation("User-Agent", $"Noxy.NET.MediaPlayer/1.0 ({Config.Contact.Trim()})");
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken) ?? throw new JsonException("The answer was empty.");
        }
        finally
        {
            _gate.Release();
        }
    }

    // Inside a quoted phrase of a search, only the quote and the backslash mean something.
    private static string Escape(string text)
    {
        return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
