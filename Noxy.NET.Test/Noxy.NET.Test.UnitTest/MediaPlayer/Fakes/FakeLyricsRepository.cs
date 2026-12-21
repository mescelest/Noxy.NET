using Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;
using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.MediaPlayer.Domain.Exceptions;

namespace Noxy.NET.Test.MediaPlayer.Fakes;

public sealed class FakeLyricsRepository(FakeStore store) : ILyricsRepository
{
    private readonly NameKeyService _nameKey = new();
    private readonly List<EntityLyrics> _pendingAddList = [];
    private readonly List<EntityLyrics> _pendingUpdateList = [];
    private readonly List<Guid> _pendingRemovalList = [];
    private readonly List<Action> _pendingSongActionList = [];
    private readonly HashSet<Guid> _pendingCoupledSongSet = [];

    // Everything a commit would do, in the order the database does it: the new rows (a duplicate key fails the whole commit), the songs, then the removals.
    public void Flush()
    {
        foreach (EntityLyrics added in _pendingAddList)
        {
            if (store.LyricsList.Any(x => x.UserID == added.UserID && x.MatchKey == added.MatchKey)) throw new MetadataKeyConflictException();
        }

        store.LyricsList.AddRange(_pendingAddList);
        _pendingAddList.Clear();

        foreach (EntityLyrics updated in _pendingUpdateList)
        {
            EntityLyrics? existing = store.LyricsList.FirstOrDefault(x => x.ID == updated.ID);
            if (existing is null) continue;

            existing.Title = updated.Title;
            existing.Artist = updated.Artist;
            existing.Album = updated.Album;
            existing.MatchKey = updated.MatchKey;
            existing.Text = updated.Text;
            existing.IsTimed = updated.IsTimed;
            existing.TimeModified = updated.TimeModified;
        }

        _pendingUpdateList.Clear();

        foreach (Action action in _pendingSongActionList) action();
        _pendingSongActionList.Clear();
        _pendingCoupledSongSet.Clear();

        foreach (EntityMediaFile song in store.MediaFileList.Where(x => x.LyricsID is { } id && _pendingRemovalList.Contains(id))) song.LyricsID = null;
        store.LyricsList.RemoveAll(x => _pendingRemovalList.Contains(x.ID));
        _pendingRemovalList.Clear();
    }

    public void AddLyrics(EntityLyrics lyrics)
    {
        if (store.LyricsAddFailure is not null) throw store.LyricsAddFailure;

        _pendingAddList.Add(Copy(lyrics));
    }

    public void UpdateLyrics(EntityLyrics lyrics)
    {
        _pendingUpdateList.Add(Copy(lyrics));
    }

    public Task<EntityLyrics?> FindLyrics(Guid id, Guid userID, CancellationToken cancellationToken = default)
    {
        EntityLyrics? found = store.LyricsList.FirstOrDefault(x => x.ID == id && x.UserID == userID);

        return Task.FromResult(found is null ? null : Copy(found));
    }

    public Task<EntityLyrics?> FindLyricsByKey(Guid userID, string matchKey, CancellationToken cancellationToken = default)
    {
        EntityLyrics? found = store.LyricsList.FirstOrDefault(x => x.UserID == userID && x.MatchKey == matchKey);

        return Task.FromResult(found is null ? null : Copy(found));
    }

    public Task<List<LyricsSummary>> GetLyricsSummaryList(Guid userID, CancellationToken cancellationToken = default)
    {
        List<LyricsSummary> list =
        [
            .. store.LyricsList.Where(x => x.UserID == userID).OrderBy(x => x.Title, StringComparer.Ordinal).ThenBy(x => x.ID)
                .Select(x => new LyricsSummary(Copy(x), store.MediaFileList.Count(f => f.LyricsID == x.ID)))
        ];

        return Task.FromResult(list);
    }

    public void RemoveLyrics(EntityLyrics lyrics)
    {
        _pendingRemovalList.Add(lyrics.ID);
    }

    public Task<Dictionary<Guid, int>> CoupleSongListByKey(Guid userID, IReadOnlyDictionary<string, Guid> lyricsIDByKey, DateTime now, CancellationToken cancellationToken = default)
    {
        store.LyricsCoupleCallCount++;

        Dictionary<Guid, int> countMap = [];
        foreach (EntityMediaFile song in store.MediaFileList.Where(x => x.UserID == userID && x.LyricsID is null && !_pendingCoupledSongSet.Contains(x.ID)).ToList())
        {
            if (!lyricsIDByKey.TryGetValue(KeyOf(song), out Guid lyricsID)) continue;

            _pendingCoupledSongSet.Add(song.ID);
            _pendingSongActionList.Add(() =>
            {
                song.LyricsID = lyricsID;
                song.TimeModified = now;
            });
            countMap[lyricsID] = countMap.GetValueOrDefault(lyricsID) + 1;
        }

        return Task.FromResult(countMap);
    }

    public Task<int> SetSongList(Guid userID, Guid lyricsID, IReadOnlyCollection<Guid> mediaFileIDList, DateTime now, CancellationToken cancellationToken = default)
    {
        List<Guid> wantedList = [.. mediaFileIDList.Distinct()];
        List<EntityMediaFile> songList = [.. store.MediaFileList.Where(x => x.UserID == userID && (wantedList.Contains(x.ID) || x.LyricsID == lyricsID))];
        if (wantedList.Any(id => songList.All(x => x.ID != id))) throw new MediaNotFoundException();

        foreach (EntityMediaFile song in songList)
        {
            bool isWanted = wantedList.Contains(song.ID);
            if (isWanted == (song.LyricsID == lyricsID)) continue;

            _pendingSongActionList.Add(() =>
            {
                song.LyricsID = isWanted ? lyricsID : null;
                song.TimeModified = now;
            });
        }

        return Task.FromResult(wantedList.Count);
    }

    public Task CoupleSong(Guid userID, Guid lyricsID, Guid mediaFileID, DateTime now, CancellationToken cancellationToken = default)
    {
        EntityMediaFile song = store.MediaFileList.FirstOrDefault(x => x.ID == mediaFileID && x.UserID == userID) ?? throw new MediaNotFoundException();

        _pendingSongActionList.Add(() =>
        {
            if (song.LyricsID == lyricsID) return;

            song.LyricsID = lyricsID;
            song.TimeModified = now;
        });

        return Task.CompletedTask;
    }

    public Task MoveSongList(Guid fromLyricsID, Guid toLyricsID, DateTime now, CancellationToken cancellationToken = default)
    {
        foreach (EntityMediaFile song in store.MediaFileList.Where(x => x.LyricsID == fromLyricsID).ToList())
        {
            _pendingSongActionList.Add(() =>
            {
                song.LyricsID = toLyricsID;
                song.TimeModified = now;
            });
        }

        return Task.CompletedTask;
    }

    public Task UncoupleSongList(Guid lyricsID, DateTime now, CancellationToken cancellationToken = default)
    {
        foreach (EntityMediaFile song in store.MediaFileList.Where(x => x.LyricsID == lyricsID).ToList())
        {
            _pendingSongActionList.Add(() =>
            {
                song.LyricsID = null;
                song.TimeModified = now;
            });
        }

        return Task.CompletedTask;
    }

    // The key a song makes: its title, its album's title and its first artist's name.
    private string KeyOf(EntityMediaFile song)
    {
        string? album = song.AlbumID is { } albumID ? store.AlbumList.FirstOrDefault(x => x.ID == albumID)?.Title : null;
        Guid? artistID = song.ArtistLinkList.OrderBy(x => x.Position).FirstOrDefault()?.ArtistID;
        string? artist = artistID is null ? null : store.ArtistList.FirstOrDefault(x => x.ID == artistID)?.Name;

        return LyricsKey.Build(_nameKey, song.Metadata?.Title ?? string.Empty, album, artist);
    }

    private static EntityLyrics Copy(EntityLyrics lyrics)
    {
        return new()
        {
            ID = lyrics.ID,
            TimeCreated = lyrics.TimeCreated,
            UserID = lyrics.UserID,
            Title = lyrics.Title,
            Artist = lyrics.Artist,
            Album = lyrics.Album,
            MatchKey = lyrics.MatchKey,
            Text = lyrics.Text,
            IsTimed = lyrics.IsTimed,
            TimeModified = lyrics.TimeModified
        };
    }
}
