using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Genres;

public record MusicBrainzReference(
    [property: JsonPropertyName("id")]
    string ID,
    [property: JsonPropertyName("title")]
    string? Title,
    [property: JsonPropertyName("genres")]
    List<MusicBrainzGenre>? Genres);
