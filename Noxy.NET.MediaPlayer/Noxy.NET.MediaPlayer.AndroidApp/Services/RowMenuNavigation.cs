using Microsoft.AspNetCore.Components;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// A slide-up menu of one thing among several on a page, named by a key. It is a step in the history, so Android's back closes it.
public static class RowMenuNavigation
{
    private const string Prefix = "row-menu:";

    extension(NavigationManager navigation)
    {
        public bool IsRowMenuOpen(string key)
        {
            return navigation.HistoryEntryState == Prefix + key;
        }

        public void OpenRowMenu(string key)
        {
            navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = Prefix + key });
        }

        // Takes the place of the menu that is open, so one step back still closes it.
        public void ReplaceRowMenu(string key)
        {
            navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = Prefix + key, ReplaceHistoryEntry = true });
        }
    }
}
