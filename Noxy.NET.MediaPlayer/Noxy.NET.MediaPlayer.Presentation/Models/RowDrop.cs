using Noxy.NET.MediaPlayer.Presentation.Enums;

namespace Noxy.NET.MediaPlayer.Presentation.Models;

// A row dragged onto another one in an ordered list. The row lands where the drag was heading: dragged down it comes after the target, dragged up it comes before it, so the line drawn on that side of the target is where the row ends up.
public sealed class RowDrop
{
    private RowDrop(Guid dragKey, DropSideEnum side, Guid? afterKey)
    {
        DragKey = dragKey;
        Side = side;
        AfterKey = afterKey;
    }

    public Guid DragKey { get; }

    public DropSideEnum Side { get; }

    // The row the dragged one ends up right after, or none when it ends up first.
    public Guid? AfterKey { get; }

    // Null when the row is dropped on itself or a key is not in the list: there is nothing to move.
    public static RowDrop? Of(IReadOnlyList<Guid> keyList, Guid dragKey, Guid targetKey)
    {
        if (dragKey == targetKey) return null;

        int dragIndex = IndexOf(keyList, dragKey);
        int targetIndex = IndexOf(keyList, targetKey);
        if (dragIndex < 0 || targetIndex < 0) return null;

        if (dragIndex < targetIndex) return new(dragKey, DropSideEnum.After, targetKey);

        return new(dragKey, DropSideEnum.Before, targetIndex == 0 ? null : keyList[targetIndex - 1]);
    }

    private static int IndexOf(IReadOnlyList<Guid> keyList, Guid key)
    {
        for (int i = 0; i < keyList.Count; i++)
        {
            if (keyList[i] == key) return i;
        }

        return -1;
    }
}
