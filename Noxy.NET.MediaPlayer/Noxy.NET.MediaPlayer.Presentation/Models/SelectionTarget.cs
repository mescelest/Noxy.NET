namespace Noxy.NET.MediaPlayer.Presentation.Models;

// What a right-click on a row acts on: every ticked row when the clicked row is one of them, otherwise only the clicked row and the ticks stay as they are.
public readonly record struct SelectionTarget(List<Guid> KeyList, bool IsTicked)
{
    public static SelectionTarget Resolve(Guid clickedKey, IReadOnlySet<Guid> selectedSet, List<Guid> selectedKeyList)
    {
        return selectedSet.Contains(clickedKey) ? new(selectedKeyList, true) : new([clickedKey], false);
    }
}
