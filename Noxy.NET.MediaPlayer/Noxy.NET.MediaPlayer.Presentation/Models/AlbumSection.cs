using Noxy.NET.MediaPlayer.Domain.Responses.Media;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// A group of an album's songs, in the order they are played. DiscNumber is 0 for the songs without a track number (Other).
public sealed record AlbumSection(AlbumSectionKindEnum Kind, int DiscNumber, IReadOnlyList<ResponseMediaFile> FileList);
