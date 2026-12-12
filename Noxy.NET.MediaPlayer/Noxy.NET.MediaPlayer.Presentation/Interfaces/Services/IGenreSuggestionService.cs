using Noxy.NET.MediaPlayer.Domain.Responses.Admin;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

public interface IGenreSuggestionService
{
    Task<ResponseGenreSuggestionStatus> GetStatus();

    Task SetEnabled(bool isEnabled);

    // The suggestions for the song, without the genres the edit already has.
    Task<List<string>> GetList(SongEdit edit, List<MetadataItem> genreList);

    // Puts the named genres in the edit, making those the user has none of. Nothing is saved to the song.
    Task Add(SongEdit edit, List<string> nameList, List<MetadataItem> genreList);
}
