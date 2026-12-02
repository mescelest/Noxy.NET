using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.MediaPlayer.Presentation.Interfaces.Services;

// What the search box and the Search page do with a result, through the playback control so it also works while this device controls another one.
public interface ISearchActionService
{
    // False, with nothing done, when the action cannot be done: an artist or an album with no songs, or a queue action on something that is not a song. Open does nothing here and returns true: the component navigates.
    Task<bool> Perform(SearchItem item, SearchActionEnum action);
}
