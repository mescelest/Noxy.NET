using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A name the game knows, or knew: a term that a patch removes stays, with the patch that removed it and what replaced it, if anything.
// A term that is not droppable is still in the game and a filter can match it, but the environment never drops it: it is there only if a player drops it.
public sealed record GameTerm(Guid ID, GameTermKindEnum Kind, string Name, string? RemovedInPatch = null, Guid? ReplacedByID = null, bool IsDroppable = true)
{
    public bool IsRemoved => RemovedInPatch is not null;
}
