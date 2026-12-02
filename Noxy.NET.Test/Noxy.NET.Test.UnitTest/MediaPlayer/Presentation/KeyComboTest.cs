using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class KeyComboTest
{
    [Fact]
    public void Parse_CtrlKeyK_SetsCtrlAndCode()
    {
        KeyCombo? combo = KeyCombo.Parse("Ctrl+KeyK");

        Assert.Equal(new KeyCombo(true, false, false, false, "KeyK"), combo);
    }

    [Fact]
    public void Parse_AllModifiers_SetsEachOne()
    {
        Assert.Equal(new KeyCombo(true, true, true, true, "F5"), KeyCombo.Parse("Ctrl+Alt+Shift+Meta+F5"));
    }

    [Fact]
    public void Parse_BareKey_HasNoModifier()
    {
        Assert.Equal(new KeyCombo(false, false, false, false, "Space"), KeyCombo.Parse("Space"));
    }

    [Theory]
    [InlineData("???")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("Ctrl+")]
    [InlineData("+KeyK")]
    [InlineData("Shift+Ctrl+KeyK")]
    [InlineData("Ctrl+Ctrl+KeyK")]
    [InlineData("Hyper+KeyK")]
    [InlineData("Ctrl")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Ctrl+Key K")]
    public void Parse_Garbage_IsNull(string? text)
    {
        Assert.Null(KeyCombo.Parse(text));
    }

    [Theory]
    [InlineData("Ctrl+KeyK")]
    [InlineData("Ctrl+Alt+Shift+Meta+Digit1")]
    [InlineData("Alt+Space")]
    [InlineData("Space")]
    public void ToString_RoundTrips(string text)
    {
        Assert.Equal(text, KeyCombo.Parse(text)!.ToString());
    }

    [Fact]
    public void HasModifier_BareKey_IsFalse()
    {
        Assert.False(KeyCombo.Parse("KeyK")!.HasModifier);
        Assert.True(KeyCombo.Parse("Shift+KeyK")!.HasModifier);
    }

    [Theory]
    [InlineData("Ctrl+KeyK", "Ctrl+K")]
    [InlineData("Alt+Digit1", "Alt+1")]
    [InlineData("Ctrl+Space", "Ctrl+Space")]
    [InlineData("Ctrl+Shift+ArrowUp", "Ctrl+Shift+ArrowUp")]
    public void Display_StripsKeyPrefix(string text, string expected)
    {
        Assert.Equal(expected, KeyCombo.Parse(text)!.Display);
    }
}
