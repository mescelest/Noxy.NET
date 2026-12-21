using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// One match in the answer of LRCLIB's search.
public record LrclibTrack(
    [property: JsonPropertyName("trackName")]
    string? TrackName,
    [property: JsonPropertyName("artistName")]
    string? ArtistName,
    [property: JsonPropertyName("albumName")]
    string? AlbumName,
    [property: JsonPropertyName("duration")]
    double? Duration,
    [property: JsonPropertyName("instrumental")]
    bool Instrumental,
    [property: JsonPropertyName("plainLyrics")]
    string? PlainLyrics,
    [property: JsonPropertyName("syncedLyrics")]
    string? SyncedLyrics);
