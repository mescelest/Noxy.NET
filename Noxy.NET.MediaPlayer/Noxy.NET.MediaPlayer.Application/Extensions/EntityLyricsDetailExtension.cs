using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Application.Extensions;

// Here and not with the other response extensions, because the lines come from the LRC parser.
public static class EntityLyricsDetailExtension
{
    extension(EntityLyrics lyrics)
    {
        public ResponseLyricsDetail ToDetailResponse()
        {
            LrcDocument document = LrcDocument.Parse(lyrics.Text);

            return new()
            {
                ID = lyrics.ID,
                Title = lyrics.Title,
                Artist = lyrics.Artist,
                Album = lyrics.Album,
                IsTimed = document.IsTimed,
                LineList = [.. document.LineList.Select(x => new ResponseLyricsLine { StartSeconds = x.Start?.TotalSeconds, Text = x.Text })]
            };
        }
    }
}
