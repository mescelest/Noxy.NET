using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Genres;

public record MusicBrainzCredit(
    [property: JsonPropertyName("artist")]
    MusicBrainzReference? Artist);
