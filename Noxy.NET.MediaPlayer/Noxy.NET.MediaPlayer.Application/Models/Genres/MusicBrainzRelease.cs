using System.Text.Json.Serialization;

namespace Noxy.NET.MediaPlayer.Application.Models.Genres;

public record MusicBrainzRelease(
    [property: JsonPropertyName("release-group")]
    MusicBrainzReference? ReleaseGroup);
