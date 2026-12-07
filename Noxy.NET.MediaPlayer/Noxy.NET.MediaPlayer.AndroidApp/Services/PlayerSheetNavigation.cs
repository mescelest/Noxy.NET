using Microsoft.AspNetCore.Components;

namespace Noxy.NET.MediaPlayer.AndroidApp.Services;

// The full player lies over the page that is showing. It is a step in the history, so Android's back closes it, and going elsewhere does too.
public static class PlayerSheetNavigation
{
    private const string State = "player";

    // The menu of the player is a step on top of the player's own, so back closes the menu first.
    private const string MenuState = "player-menu";
    private const string SessionsState = "player-sessions";

    extension(NavigationManager navigation)
    {
        public bool IsPlayerOpen => navigation.HistoryEntryState is State or MenuState or SessionsState;
        public bool IsPlayerMenuOpen => navigation.HistoryEntryState == MenuState;

        public bool IsPlayerSessionsOpen => navigation.HistoryEntryState == SessionsState;

        public void OpenPlayerSessions()
        {
            navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = SessionsState });
        }

        public void OpenPlayerMenu()
        {
            navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = MenuState });
        }

        public void OpenPlayer()
        {
            if (!navigation.IsPlayerOpen) navigation.NavigateTo(navigation.Uri, new NavigationOptions { HistoryEntryState = State });
        }
    }
}
