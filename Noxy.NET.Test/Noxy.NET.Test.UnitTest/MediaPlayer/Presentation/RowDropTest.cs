using Noxy.NET.MediaPlayer.Presentation.Enums;
using Noxy.NET.MediaPlayer.Presentation.Models;

namespace Noxy.NET.Test.MediaPlayer.Presentation;

public class RowDropTest
{
    private readonly List<Guid> _keyList = [.. Enumerable.Range(0, 5).Select(_ => Guid.CreateVersion7())];

    [Fact]
    public void DraggingDown_LandsAfterTheTarget_AndTheLineIsBelowIt()
    {
        RowDrop drop = RowDrop.Of(_keyList, _keyList[0], _keyList[2])!;

        Assert.Equal(DropSideEnum.After, drop.Side);
        Assert.Equal(_keyList[2], drop.AfterKey);
    }

    [Fact]
    public void DraggingUp_LandsBeforeTheTarget_AndTheLineIsAboveIt()
    {
        RowDrop drop = RowDrop.Of(_keyList, _keyList[4], _keyList[2])!;

        Assert.Equal(DropSideEnum.Before, drop.Side);
        Assert.Equal(_keyList[1], drop.AfterKey);
    }

    [Fact]
    public void DraggingUpOntoTheFirstRow_HasNoKeyToComeAfter()
    {
        RowDrop drop = RowDrop.Of(_keyList, _keyList[3], _keyList[0])!;

        Assert.Equal(DropSideEnum.Before, drop.Side);
        Assert.Null(drop.AfterKey);
    }

    [Fact]
    public void DraggingDownOntoTheLastRow_LandsAfterIt()
    {
        RowDrop drop = RowDrop.Of(_keyList, _keyList[0], _keyList[4])!;

        Assert.Equal(DropSideEnum.After, drop.Side);
        Assert.Equal(_keyList[4], drop.AfterKey);
    }

    [Fact]
    public void NextToTheDraggedRow_TheLandingIsStillOnTheSideOfTheMove()
    {
        Assert.Equal(DropSideEnum.After, RowDrop.Of(_keyList, _keyList[1], _keyList[2])!.Side);
        Assert.Equal(DropSideEnum.Before, RowDrop.Of(_keyList, _keyList[2], _keyList[1])!.Side);
    }

    [Fact]
    public void DroppingOnItself_IsNoDrop()
    {
        Assert.Null(RowDrop.Of(_keyList, _keyList[1], _keyList[1]));
    }

    [Fact]
    public void AKeyThatIsNotInTheList_IsNoDrop()
    {
        Assert.Null(RowDrop.Of(_keyList, Guid.CreateVersion7(), _keyList[1]));
        Assert.Null(RowDrop.Of(_keyList, _keyList[1], Guid.CreateVersion7()));
    }
}
