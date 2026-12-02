using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SearchHotkeyRuleTest
{
    [Theory]
    [InlineData("Ctrl+KeyK")]
    [InlineData("Alt+Shift+Digit1")]
    [InlineData("Ctrl+Space")]
    public void Check_AComboWithAModifierAndNoClash_IsNull(string text)
    {
        Assert.Null(SearchHotkeyRule.Check(text));
    }

    [Fact]
    public void Check_BareKeyK_NeedsModifier()
    {
        Assert.Equal(PresentationTexts.SearchHotkeyNeedsModifier, SearchHotkeyRule.Check("KeyK"));
    }

    [Theory]
    [InlineData("???")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Shift+Ctrl+KeyK")]
    public void Check_Garbage_IsInvalid(string? text)
    {
        Assert.Equal(PresentationTexts.SearchHotkeyInvalid, SearchHotkeyRule.Check(text));
    }

    [Theory]
    [InlineData("Space")]
    [InlineData("MediaTrackNext")]
    public void Check_ABindingOfTheApp_ReportsTheClash(string key)
    {
        Assert.Equal(string.Format(PresentationTexts.SearchHotkeyClash, key), SearchHotkeyRule.Check(key));
    }
}
