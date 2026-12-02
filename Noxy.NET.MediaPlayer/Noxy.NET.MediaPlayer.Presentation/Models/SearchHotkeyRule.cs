using Noxy.NET.MediaPlayer.Presentation.Declarations;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What a combination has to be to open the search box. The control that records it checks nothing; this does.
public static class SearchHotkeyRule
{
    // The reason the text cannot be the search hotkey, or null when it can: it has to be a combination of keys, it may not be a binding of the app (Space and the media keys), and it needs a modifier so that typing a letter does not open the box.
    public static string? Check(string? text)
    {
        if (KeyCombo.Parse(text) is not { } combo) return PresentationTexts.SearchHotkeyInvalid;
        if (HotkeyCatalog.FindClash(combo) is { } clash) return string.Format(PresentationTexts.SearchHotkeyClash, clash.Key);

        return combo.HasModifier ? null : PresentationTexts.SearchHotkeyNeedsModifier;
    }
}
