namespace Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

// What clashes. Here is this device, there is the server.
public enum MergeConflictEnum
{
    BothChanged,
    DeletedHere,
    DeletedThere
}
