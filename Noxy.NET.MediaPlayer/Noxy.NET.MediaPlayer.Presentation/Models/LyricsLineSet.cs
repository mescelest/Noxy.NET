using Noxy.NET.MediaPlayer.Domain.Responses.Lyrics;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// The lines of one set of lyrics, with the question the viewer asks while the song plays: which line is the current one.
public sealed class LyricsLineSet(ResponseLyricsDetail detail)
{
    public Guid ID { get; } = detail.ID;
    public string Title { get; } = detail.Title;
    public string? Artist { get; } = detail.Artist;
    public bool IsTimed { get; } = detail.IsTimed;
    public IReadOnlyList<ResponseLyricsLine> LineList { get; } = detail.LineList;

    // The index of the last line that has started at the position, or -1 before the first one and for plain lyrics. A line with no start is never the current one. The lines are in time order, so the search can stop at the first line that starts later.
    public int CurrentIndexAt(TimeSpan position)
    {
        if (!IsTimed) return -1;

        int current = -1;
        for (int index = 0; index < LineList.Count; index++)
        {
            if (LineList[index].StartSeconds is not { } start) continue;
            if (start > position.TotalSeconds) break;

            current = index;
        }

        return current;
    }
}
