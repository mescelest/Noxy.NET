using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

namespace Noxy.NET.PoE2ItemFilter.Application.Interfaces;

// The publications on the server, as the signed-in user. Throws RemoteException.
public interface IPublicationRemote
{
    Task<string?> GetPublisherName();

    Task SetPublisherName(string name);

    Task<PublicationInfo> Publish(PublicationPublish publish);

    Task<PublicationInfo> ReadPublication(Guid id);

    Task<PublicationVersion> ReadVersion(Guid id, int number);

    // Those of the list the user may see.
    Task<IReadOnlyList<PublicationInfo>> ReadPublicationList(IReadOnlyList<Guid> idList);

    Task<PublicationSearchResult> Search(PublicationSearch search);

    Task Unpublish(Guid id);
}
