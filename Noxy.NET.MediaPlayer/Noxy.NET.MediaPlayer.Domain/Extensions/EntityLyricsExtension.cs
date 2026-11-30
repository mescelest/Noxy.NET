using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Domain.Extensions;

public static class EntityLyricsExtension
{
    extension(EntityLyrics lyrics)
    {
        public ResponseLyrics ToResponse(int songCount)
        {
            return new()
            {
                ID = lyrics.ID,
                Title = lyrics.Title,
                Artist = lyrics.Artist,
                Album = lyrics.Album,
                IsTimed = lyrics.IsTimed,
                SongCount = songCount,
                // Stored as UTC, but the database hands it back without a kind, which would serialize without a "Z".
                TimeModified = DateTime.SpecifyKind(lyrics.TimeModified, DateTimeKind.Utc)
            };
        }
    }
}
