using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The publications on the server. What the user may not see is as if it were not there.
public interface IPublicationStore
{
    Task<string?> GetPublisherName(Guid userID, CancellationToken cancellationToken = default);

    // False when another account has the name.
    Task<bool> SetPublisherName(Guid userID, string name, CancellationToken cancellationToken = default);

    Task<PublicationPublishResult> Publish(Guid userID, PublicationPublish publish, CancellationToken cancellationToken = default);

    Task<PublicationInfo?> Read(Guid userID, Guid id, CancellationToken cancellationToken = default);

    Task<PublicationVersion?> ReadVersion(Guid userID, Guid id, int number, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PublicationInfo>> ReadList(Guid userID, IReadOnlyList<Guid> idList, CancellationToken cancellationToken = default);

    // Those the user may see that match. Unpublished ones are only among one's own.
    Task<PublicationSearchResult> Search(Guid userID, PublicationSearch search, CancellationToken cancellationToken = default);

    // False when the publication is not the user's.
    Task<bool> Unpublish(Guid userID, Guid id, CancellationToken cancellationToken = default);
}
