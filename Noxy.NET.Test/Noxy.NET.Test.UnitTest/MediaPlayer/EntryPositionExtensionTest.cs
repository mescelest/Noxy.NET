using Noxy.NET.MediaPlayer.Presentation.Extensions;

namespace Noxy.NET.Test.MediaPlayer;

public class EntryPositionExtensionTest
{
    // The place an entry ends up at, when the entry at one place is dropped before or after the entry at another.
    [Theory]
    [InlineData(0, 2, true, 2)]
    [InlineData(0, 2, false, 1)]
    [InlineData(3, 1, false, 1)]
    [InlineData(3, 1, true, 2)]
    [InlineData(1, 2, false, 1)]
    public void ADroppedEntry_EndsUpWhereItWasDropped(int from, int target, bool after, int expected)
    {
        Assert.Equal(expected, from.PositionAfterDrop(target, after));
    }
}
