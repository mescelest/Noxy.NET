using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Genres;

public record MusicBrainzGenre(
    [property: JsonPropertyName("name")]
    string Name,
    [property: JsonPropertyName("count")]
    int Count);
