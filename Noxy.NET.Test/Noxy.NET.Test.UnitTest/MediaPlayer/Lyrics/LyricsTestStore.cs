using Noxy.NET.MediaPlayer.Application.Models.Lyrics;
using Noxy.NET.MediaPlayer.Application.Services;
using Noxy.NET.MediaPlayer.Domain.Entities;
using Noxy.NET.Test.MediaPlayer.Fakes;

namespace Noxy.NET.Test.MediaPlayer.Lyrics;

// Fills a FakeStore with the songs and lyrics the lyrics handler tests need.
public sealed class LyricsTestStore(FakeStore store, Guid userID)
{
    private readonly NameKeyService _nameKey = new();

    public string Key(string title, string? album = null, string? artist = null) => LyricsKey.Build(_nameKey, title, album, artist);

    public EntityMediaFile AddSong(string title, string? album = null, string? artist = null, Guid? userID1 = null, Guid? lyricsID = null)
    {
        Guid owner = userID1 ?? userID;
        EntityMediaFile file = new()
        {
            FilePath = $"{Guid.CreateVersion7()}.mp3",
            ContentType = "audio/mpeg",
            SizeBytes = 3,
            ContentHash = new('a', 64),
            UserID = owner,
            TimeModified = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            LyricsID = lyricsID
        };
        file.Metadata = new() { Title = title, MediaFileID = file.ID };

        if (album is not null)
        {
            EntityAlbum entity = store.AlbumList.FirstOrDefault(x => x.UserID == owner && x.Title == album) ?? new() { UserID = owner, Title = album, TitleKey = _nameKey.GetKey(album), IdentityKey = _nameKey.GetKey(album) };
            if (!store.AlbumList.Contains(entity)) store.AlbumList.Add(entity);
            file.AlbumID = entity.ID;
        }

        if (artist is not null)
        {
            EntityArtist entity = store.ArtistList.FirstOrDefault(x => x.UserID == owner && x.Name == artist) ?? new() { UserID = owner, Name = artist, NameKey = _nameKey.GetKey(artist) };
            if (!store.ArtistList.Contains(entity)) store.ArtistList.Add(entity);
            file.ArtistLinkList.Add(new() { MediaFileID = file.ID, ArtistID = entity.ID, Position = 0 });
        }

        store.MediaFileList.Add(file);
        return file;
    }

    public EntityLyrics AddLyrics(string title, string text = "words", string? album = null, string? artist = null, Guid? userID1 = null)
    {
        EntityLyrics lyrics = new()
        {
            UserID = userID1 ?? userID,
            Title = title,
            Album = album,
            Artist = artist,
            MatchKey = Key(title, album, artist),
            Text = text,
            IsTimed = text.StartsWith('[')
        };

        store.LyricsList.Add(lyrics);
        return lyrics;
    }
}
