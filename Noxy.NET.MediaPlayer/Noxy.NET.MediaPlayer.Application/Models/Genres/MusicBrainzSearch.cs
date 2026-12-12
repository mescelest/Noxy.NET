using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Genres;

public record MusicBrainzSearch(
    [property: JsonPropertyName("recordings")]
    List<MusicBrainzRecording>? Recordings);
