namespace Noxy.NET.PoE2ItemFilter.Domain.Services;

// The entries of an ordered list changed in two places. An entry removed by either side is out, one added by either is in.
public static class ListMerge
{
    // Null when both sides put what they share in another order, and not the same one.
    public static IReadOnlyList<Guid>? Of(IReadOnlyList<Guid> before, IReadOnlyList<Guid> mine, IReadOnlyList<Guid> theirs)
    {
        bool isMineReordered = IsReordered(before, mine);
        bool isTheirsReordered = IsReordered(before, theirs);
        if (isMineReordered && isTheirsReordered)
        {
            List<Guid> mineShared = [.. mine.Where(x => before.Contains(x) && theirs.Contains(x))];
            List<Guid> theirsShared = [.. theirs.Where(x => before.Contains(x) && mine.Contains(x))];
            if (!mineShared.SequenceEqual(theirsShared)) return null;
        }

        // The order is the one of the side that reordered; the other side's additions are put into it.
        (IReadOnlyList<Guid> spine, IReadOnlyList<Guid> other) = isMineReordered && !isTheirsReordered ? (mine, theirs) : (theirs, mine);

        HashSet<Guid> removed = [.. before.Where(x => !mine.Contains(x) || !theirs.Contains(x))];
        List<Guid> result = [.. spine.Where(x => !removed.Contains(x))];

        // After the entry it follows there, or first when none of those before it is here.
        int next = 0;
        foreach (Guid id in other.Where(x => !removed.Contains(x)))
        {
            int index = result.IndexOf(id);
            if (index != -1)
            {
                next = index + 1;
                continue;
            }

            result.Insert(next++, id);
        }

        return result;
    }

    private static bool IsReordered(IReadOnlyList<Guid> before, IReadOnlyList<Guid> after) => !before.Where(after.Contains).SequenceEqual(after.Where(before.Contains));
}
