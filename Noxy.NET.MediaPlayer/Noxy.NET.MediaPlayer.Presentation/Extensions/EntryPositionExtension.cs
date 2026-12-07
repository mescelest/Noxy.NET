namespace Noxy.NET.MediaPlayer.Presentation.Extensions;

public static class EntryPositionExtension
{
    extension(int position)
    {
        // The place a dragged entry takes when dropped before or after the entry at the target place. Entries between the two places close up behind it.
        public int PositionAfterDrop(int targetPosition, bool after)
        {
            if (position < targetPosition) return after ? targetPosition : targetPosition - 1;

            return after ? targetPosition + 1 : targetPosition;
        }
    }
}
