using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Genres;

public record MusicBrainzEntity(
    [property: JsonPropertyName("genres")]
    List<MusicBrainzGenre>? Genres);
