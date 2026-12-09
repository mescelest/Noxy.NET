namespace Noxy.NET.MediaPlayer.Application.Models.Playlist;

public record PlaylistStamp(Guid ID, DateTime TimeModified, DateTime? TimeLastPlayed = null, int Position = 0, int? ArtHue = null, TimeSpan Duration = default);
