using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Genres;

public record MusicBrainzRecording(
    [property: JsonPropertyName("id")]
    string ID,
    [property: JsonPropertyName("score")]
    int Score,
    [property: JsonPropertyName("releases")]
    List<MusicBrainzRelease>? Releases,
    [property: JsonPropertyName("artist-credit")]
    List<MusicBrainzCredit>? ArtistCredit,
    [property: JsonPropertyName("genres")]
    List<MusicBrainzGenre>? Genres);
