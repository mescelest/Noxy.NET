using Microsoft.EntityFrameworkCore;
using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;
using Noxy.NET.MediaPlayer.Persistence.Interfaces.Mappers;
using Noxy.NET.MediaPlayer.Persistence.Tables.Lyrics;
using Noxy.NET.MediaPlayer.Persistence.Tables.Media;

namespace Noxy.NET.MediaPlayer.Persistence.Repositories;

public class LyricsRepository(DataContext context, IEntityToTableMapper mapperE2T, ITableToEntityMapper mapperT2E) : ILyricsRepository
{
    // Keys have no state, so the repository can make its own.
    private static readonly NameKeyService ServiceNameKey = new();

    public void UpdateLyrics(EntityLyrics lyrics)
    {
        context.Lyrics.Update(mapperE2T.Map(lyrics));
    }

    public void AddLyrics(EntityLyrics lyrics)
    {
        context.Lyrics.Add(mapperE2T.Map(lyrics));
    }

    public async Task<EntityLyrics?> FindLyrics(Guid id, Guid userID, CancellationToken cancellationToken = default)
    {
        TableLyrics? table = await context.Lyrics.AsNoTracking().FirstOrDefaultAsync(x => x.ID == id && x.UserID == userID, cancellationToken);

        return table is null ? null : mapperT2E.Map(table);
    }

    public async Task<EntityLyrics?> FindLyricsByKey(Guid userID, string matchKey, CancellationToken cancellationToken = default)
    {
        TableLyrics? table = await context.Lyrics.AsNoTracking().FirstOrDefaultAsync(x => x.UserID == userID && x.MatchKey == matchKey, cancellationToken);

        return table is null ? null : mapperT2E.Map(table);
    }

    public async Task<List<LyricsSummary>> GetLyricsSummaryList(Guid userID, CancellationToken cancellationToken = default)
    {
        var list = await context.Lyrics.AsNoTracking()
            .Where(x => x.UserID == userID)
            .OrderBy(x => x.Title)
            .ThenBy(x => x.ID)
            .Select(x => new { Table = x, SongCount = context.MediaFile.Count(f => f.LyricsID == x.ID) })
            .ToListAsync(cancellationToken);

        return [.. list.Select(x => new LyricsSummary(mapperT2E.Map(x.Table), x.SongCount))];
    }

    public void RemoveLyrics(EntityLyrics lyrics)
    {
        context.Lyrics.Remove(mapperE2T.Map(lyrics));
    }

    public async Task<Dictionary<Guid, int>> CoupleSongListByKey(Guid userID, IReadOnlyDictionary<string, Guid> lyricsIDByKey, DateTime now, CancellationToken cancellationToken = default)
    {
        if (lyricsIDByKey.Count == 0) return [];

        // The key is made of three tables, so it is worked out here; a user's library is small. The songs are tracked, so the commit saves them.
        List<TableMediaFile> candidateList = await context.MediaFile
            .Include(x => x.Metadata)
            .Include(x => x.Album)
            .Include(x => x.ArtistLinkList).ThenInclude(x => x.Artist)
            .Where(x => x.UserID == userID && x.LyricsID == null)
            .ToListAsync(cancellationToken);

        Dictionary<Guid, int> countMap = [];
        foreach (TableMediaFile song in candidateList)
        {
            string? artist = song.ArtistLinkList.OrderBy(x => x.Position).FirstOrDefault()?.Artist?.Name;
            if (song.Metadata is null || !lyricsIDByKey.TryGetValue(LyricsKey.Build(ServiceNameKey, song.Metadata.Title, song.Album?.Title, artist), out Guid lyricsID)) continue;

            song.LyricsID = lyricsID;
            song.TimeModified = now;
            countMap[lyricsID] = countMap.GetValueOrDefault(lyricsID) + 1;
        }

        return countMap;
    }

    public async Task<int> SetSongList(Guid userID, Guid lyricsID, IReadOnlyCollection<Guid> mediaFileIDList, DateTime now, CancellationToken cancellationToken = default)
    {
        List<Guid> wantedList = [.. mediaFileIDList.Distinct()];

        // The songs asked for and the songs coupled now, the user's own only; the songs are tracked, so the commit saves them.
        List<TableMediaFile> songList = await context.MediaFile.Where(x => x.UserID == userID && (wantedList.Contains(x.ID) || x.LyricsID == lyricsID)).ToListAsync(cancellationToken);
        if (wantedList.Any(id => songList.All(x => x.ID != id))) throw new MediaNotFoundException();

        foreach (TableMediaFile song in songList)
        {
            bool isWanted = wantedList.Contains(song.ID);
            if (isWanted == (song.LyricsID == lyricsID)) continue;

            song.LyricsID = isWanted ? lyricsID : null;
            song.TimeModified = now;
        }

        return wantedList.Count;
    }

    public async Task CoupleSong(Guid userID, Guid lyricsID, Guid mediaFileID, DateTime now, CancellationToken cancellationToken = default)
    {
        // The song is tracked, so the commit saves it.
        TableMediaFile song = await context.MediaFile.FirstOrDefaultAsync(x => x.ID == mediaFileID && x.UserID == userID, cancellationToken) ?? throw new MediaNotFoundException();
        if (song.LyricsID == lyricsID) return;

        song.LyricsID = lyricsID;
        song.TimeModified = now;
    }

    public async Task MoveSongList(Guid fromLyricsID, Guid toLyricsID, DateTime now, CancellationToken cancellationToken = default)
    {
        List<TableMediaFile> songList = await context.MediaFile.Where(x => x.LyricsID == fromLyricsID).ToListAsync(cancellationToken);

        foreach (TableMediaFile song in songList)
        {
            song.LyricsID = toLyricsID;
            song.TimeModified = now;
        }
    }

    public async Task UncoupleSongList(Guid lyricsID, DateTime now, CancellationToken cancellationToken = default)
    {
        List<TableMediaFile> songList = await context.MediaFile.Where(x => x.LyricsID == lyricsID).ToListAsync(cancellationToken);

        foreach (TableMediaFile song in songList)
        {
            song.LyricsID = null;
            song.TimeModified = now;
        }
    }
}
