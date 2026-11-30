using Noxy.NET.MediaPlayer.Domain.Entities;

namespace Noxy.NET.MediaPlayer.Application.Models.Lyrics;

// The lyrics with the number of songs coupled to them.
public record LyricsSummary(EntityLyrics Lyrics, int SongCount);
