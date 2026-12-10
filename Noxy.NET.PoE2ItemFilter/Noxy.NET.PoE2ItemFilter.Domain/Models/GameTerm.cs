using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.PoE2ItemFilter.Domain.Models;

// A name the game knows, or knew: a term that a patch removes stays, with the patch that removed it and what replaced it, if anything.
public sealed record GameTerm(Guid ID, GameTermKindEnum Kind, string Name, string? RemovedInPatch = null, Guid? ReplacedByID = null)
{
    public bool IsRemoved => RemovedInPatch is not null;
}
