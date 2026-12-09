using Microsoft.AspNetCore.Components;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The menu of an artist, an album or a genre is opened from the header and drawn by the page. It is a step in the history, so Android's back closes it.
public static class MetadataMenuNavigation
{
    private const string State = "metadata-menu";

    extension(NavigationManager navigation)
    {
        public bool IsMetadataMenuOpen => navigation.HistoryEntryState == State;

        public void OpenMetadataMenu()
        {
            navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = State });
        }
    }
}
