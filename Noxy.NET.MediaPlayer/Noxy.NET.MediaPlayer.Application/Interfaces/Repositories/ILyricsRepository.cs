using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Domain.Entities;

namespace Noxy.NET.MediaPlayer.Application.Interfaces.Repositories;

public interface ILyricsRepository
{
    void AddLyrics(EntityLyrics lyrics);

    // Saves the lyrics row (title, artist, album, key, text, timed flag, modified time) as it is now, not the songs coupled to it.
    void UpdateLyrics(EntityLyrics lyrics);

    // Scoped to the owner: another user's lyrics come back as null.
    Task<EntityLyrics?> FindLyrics(Guid id, Guid userID, CancellationToken cancellationToken = default);

    Task<EntityLyrics?> FindLyricsByKey(Guid userID, string matchKey, CancellationToken cancellationToken = default);

    // By title, then ID, each with the number of songs coupled to it.
    Task<List<LyricsSummary>> GetLyricsSummaryList(Guid userID, CancellationToken cancellationToken = default);

    // Makes the list exactly the songs coupled to the lyrics: the songs in it get these lyrics (a song that had other lyrics is moved), the songs that were coupled and are not in it get none. Every song that changed gets a new modified time. Throws MediaNotFoundException when an ID is not one of the user's songs, and changes nothing then. Returns how many songs are coupled afterwards. Saved with the next commit.
    Task<int> SetSongList(Guid userID, Guid lyricsID, IReadOnlyCollection<Guid> mediaFileIDList, DateTime now, CancellationToken cancellationToken = default);

    // Couples the one song to the lyrics, moving it off any other lyrics, and bumps its modified time; a song that has these lyrics already is left alone. Throws MediaNotFoundException when it is not one of the user's songs. Saved with the next commit.
    Task CoupleSong(Guid userID, Guid lyricsID, Guid mediaFileID, DateTime now, CancellationToken cancellationToken = default);

    // Couples every song of the first lyrics to the second, bumping them. The first lyrics are meant to be removed in the same commit. Saved with the next commit.
    Task MoveSongList(Guid fromLyricsID, Guid toLyricsID, DateTime now, CancellationToken cancellationToken = default);

    // The database uncouples its songs; call UncoupleSongList first so their modified time moves too.
    void RemoveLyrics(EntityLyrics lyrics);

    // Couples the user's songs that have no lyrics to the lyrics whose key their title, album and first artist make (the keys map to lyrics IDs), and returns how many songs each set of lyrics got; a set that got none is not in the result. The songs are looked at once for all the keys. Saved with the next commit, which also stamps the songs as modified.
    Task<Dictionary<Guid, int>> CoupleSongListByKey(Guid userID, IReadOnlyDictionary<string, Guid> lyricsIDByKey, DateTime now, CancellationToken cancellationToken = default);

    // Uncouples every song of the lyrics, stamping them as modified, so a device that holds the library sees it. Saved with the next commit.
    Task UncoupleSongList(Guid lyricsID, DateTime now, CancellationToken cancellationToken = default);
}
