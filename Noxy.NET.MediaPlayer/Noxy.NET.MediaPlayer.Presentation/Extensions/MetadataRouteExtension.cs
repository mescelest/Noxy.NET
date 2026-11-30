using System.ComponentModel;
using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class MetadataRouteExtension
{
    extension(MetadataKindEnum kind)
    {
        // The page of an artist, an album or a genre, relative to the base (like the playlist's "playlist/{id}").
        public string ToRoute(Guid id)
        {
            return kind switch
            {
                MetadataKindEnum.Artist => $"artist/{id}",
                MetadataKindEnum.Album => $"album/{id}",
                MetadataKindEnum.Genre => $"genre/{id}",
                _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(MetadataKindEnum))
            };
        }
    }
}
