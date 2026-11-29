using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class SelectionTargetTest
{
    private static readonly Guid A = Guid.CreateVersion7();
    private static readonly Guid B = Guid.CreateVersion7();
    private static readonly Guid C = Guid.CreateVersion7();
    private static readonly Guid D = Guid.CreateVersion7();

    [Fact]
    public void Resolve_ATickedRow_ActsOnAllTickedRows()
    {
        SelectionTarget target = SelectionTarget.Resolve(B, new HashSet<Guid> { A, B, C }, [A, B, C]);

        Assert.Equal([A, B, C], target.KeyList);
        Assert.True(target.IsTicked);
    }

    [Fact]
    public void Resolve_AnUntickedRow_ActsOnThatRowOnly()
    {
        SelectionTarget target = SelectionTarget.Resolve(D, new HashSet<Guid> { A, B, C }, [A, B, C]);

        Assert.Equal([D], target.KeyList);
        Assert.False(target.IsTicked);
    }

    [Fact]
    public void Resolve_WithNothingTicked_ActsOnTheClickedRow()
    {
        SelectionTarget target = SelectionTarget.Resolve(A, new HashSet<Guid>(), []);

        Assert.Equal([A], target.KeyList);
        Assert.False(target.IsTicked);
    }

    [Fact]
    public void Resolve_ReturnsTheListInPageOrder()
    {
        List<Guid> pageOrder = [C, A, B];

        SelectionTarget target = SelectionTarget.Resolve(A, new HashSet<Guid> { A, B, C }, pageOrder);

        Assert.Equal(pageOrder, target.KeyList);
    }
}
