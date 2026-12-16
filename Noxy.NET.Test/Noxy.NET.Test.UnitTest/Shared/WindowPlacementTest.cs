using System.Globalization;
using Noxy.NET.Shared.Models;

namespace Noxy.NET.Test.Shared;

public class WindowPlacementTest
{
    private static readonly ScreenRect Primary = new(0, 0, 1920, 1040);
    private static readonly ScreenRect Left = new(-1920, 0, 1920, 1040);

    #region -- Saving and reading --

    // A placement kept by an older version must still be read, so the text is pinned.
    [Fact]
    public void Serialize_KeepsTheStoredFormat()
    {
        Assert.Equal("-1500;20;1100;700;1", new WindowPlacement(-1500, 20, 1100, 700, true).Serialize());
        Assert.Equal(";;900;600;0", new WindowPlacement(null, null, 900, 600, false).Serialize());
    }

    [Fact]
    public void Serialize_ThenParse_GivesTheSamePlacement_AlsoWithNegativePositionsAndAMaximisedWindow()
    {
        WindowPlacement placement = new(-1500, -20, 1100, 700, true);

        Assert.Equal(placement, WindowPlacement.Parse(placement.Serialize()));
    }

    [Fact]
    public void Serialize_IsTheSameInEveryCulture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            // Swedish writes a negative number with a real minus sign (U+2212), which no parser of ours reads.
            CultureInfo.CurrentCulture = new("sv-SE");

            Assert.Equal("-10;20;1000;800;0", new WindowPlacement(-10, 20, 1000, 800, false).Serialize());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Serialize_OfAPlacementWithoutAPosition_ParsesBackWithoutOne()
    {
        WindowPlacement placement = new(null, null, 900, 600, false);

        Assert.Equal(placement, WindowPlacement.Parse(placement.Serialize()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1;2;3")]
    [InlineData("1;2;3;4;5;6")]
    [InlineData("a;b;c;d;e")]
    [InlineData("0;0;0;600;0")]
    [InlineData("0;0;800;-1;0")]
    [InlineData("0;0;800;600;2")]
    public void Parse_OfSomethingThatIsNotAPlacement_IsNull(string? text)
    {
        Assert.Null(WindowPlacement.Parse(text));
    }

    #endregion -- Saving and reading --

    #region -- Fitting to the screens --

    [Fact]
    public void FitTo_AWindowThatFits_IsLeftAlone()
    {
        WindowPlacement placement = new(100, 80, 1200, 800, false);

        Assert.Equal(placement, placement.FitTo([Primary], 800));
    }

    [Fact]
    public void FitTo_ANarrowerWindowThanTheMinimum_IsMadeAsWideAsTheMinimum()
    {
        WindowPlacement fitted = new WindowPlacement(100, 80, 500, 800, false).FitTo([Primary], 800);

        Assert.Equal(800, fitted.Width);
    }

    [Fact]
    public void FitTo_AWindowBiggerThanTheScreen_IsMadeToFit_AndPutBackOnIt()
    {
        WindowPlacement fitted = new WindowPlacement(-50, -50, 3000, 2000, false).FitTo([Primary], 800);

        Assert.Equal(new(0, 0, 1920, 1040, false), fitted);
    }

    [Fact]
    public void FitTo_AWindowPartlyOffTheScreen_IsMovedBackInsideIt()
    {
        WindowPlacement fitted = new WindowPlacement(1500, 900, 1000, 600, false).FitTo([Primary], 800);

        Assert.Equal(new(920, 440, 1000, 600, false), fitted);
    }

    [Fact]
    public void FitTo_AWindowOnASecondScreen_StaysThereWhileThatScreenIsConnected()
    {
        WindowPlacement placement = new(-1700, 100, 1000, 700, false);

        Assert.Equal(placement, placement.FitTo([Primary, Left], 800));
    }

    [Fact]
    public void FitTo_AWindowOnAScreenThatIsGone_LosesItsPosition_ButKeepsItsSize()
    {
        WindowPlacement fitted = new WindowPlacement(-1700, 100, 1000, 700, true).FitTo([Primary], 800);

        Assert.Equal(new(null, null, 1000, 700, true), fitted);
    }

    [Fact]
    public void FitTo_AWindowOverTwoScreens_GoesToTheOneItCoversMost()
    {
        // 1200 wide, 300 of it on the left screen and 900 on the primary.
        WindowPlacement fitted = new WindowPlacement(-300, 100, 1200, 700, false).FitTo([Left, Primary], 800);

        Assert.Equal(new(0, 100, 1200, 700, false), fitted);
    }

    [Fact]
    public void FitTo_WithNoScreenToGoBy_KeepsThePlacement_ButNotBelowTheMinimum()
    {
        WindowPlacement fitted = new WindowPlacement(10, 10, 600, 500, false).FitTo([], 800);

        Assert.Equal(new(10, 10, 800, 500, false), fitted);
    }

    #endregion -- Fitting to the screens --
}
