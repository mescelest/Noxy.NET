namespace Noxy.NET.MediaPlayer.Presentation.Enums;

public enum HotkeyActionEnum
{
    PlayPause,
    Next,
    Previous,

    // Pauses and returns to the start of the item.
    Stop,

    // Opens the search box. Not handled by the HotkeyService: the search box opens it, with the combo of the setting SearchHotkey.
    Search
}
