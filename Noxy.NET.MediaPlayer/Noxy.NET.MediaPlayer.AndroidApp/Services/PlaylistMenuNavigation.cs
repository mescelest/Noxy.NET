using Microsoft.AspNetCore.Components;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The menu of a playlist is opened from the header and drawn by the page. It is a step in the history, so Android's back closes it.
public static class PlaylistMenuNavigation
{
    private const string State = "playlist-menu";

    extension(NavigationManager navigation)
    {
        public bool IsPlaylistMenuOpen => navigation.HistoryEntryState == State;

        public void OpenPlaylistMenu()
        {
            navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = State });
        }
    }
}
