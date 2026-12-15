using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The libraries the server keeps, one for each user.
public interface IServerLibraryStore
{
    // The items changed after the revision; all of them after 0.
    Task<LibrarySnapshot> Read(Guid userID, long since, CancellationToken cancellationToken = default);

    // All of the changes or none: refused when the library has moved on from the base revision.
    Task<PushResult> Push(Guid userID, long baseRevision, IReadOnlyList<LibraryItem> changeList, CancellationToken cancellationToken = default);
}
