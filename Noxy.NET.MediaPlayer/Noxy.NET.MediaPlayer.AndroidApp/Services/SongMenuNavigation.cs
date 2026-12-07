using Microsoft.AspNetCore.Components;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The menu of a song in a list. It is a step in the history, so Android's back closes it.
public static class SongMenuNavigation
{
    private const string State = "song-menu";

    extension(NavigationManager navigation)
    {
        public bool IsSongMenuOpen => navigation.HistoryEntryState == State;

        public void OpenSongMenu()
        {
            navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = State });
        }
    }
}
