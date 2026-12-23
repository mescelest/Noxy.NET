using Noxy.NET.PoE2ItemFilter.Application.Exceptions;
using Noxy.NET.PoE2ItemFilter.Application.Interfaces;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;

namespace Noxy.NET.Test.PoE2ItemFilter.Fakes;

// A server of publications in memory. Unreachable makes every call fail as the real client does.
public class FakePublicationRemote : IPublicationRemote
{
    public bool IsUnreachable { get; set; }
    public string? PublisherName { get; set; }
    public List<PublicationPublish> PublishedList { get; } = [];
    public List<PublicationInfo> InfoList { get; } = [];
    public List<PublicationVersion> VersionList { get; } = [];
    public List<Guid> UnpublishedList { get; } = [];
    public List<PublicationSearch> SearchList { get; } = [];
    public PublicationSearchResult SearchResult { get; set; } = new([], false);

    public Task<PublicationSearchResult> Search(PublicationSearch search) => Answer(() =>
    {
        SearchList.Add(search);
        return SearchResult;
    });

    public Task<string?> GetPublisherName() => Answer(() => PublisherName);

    public Task SetPublisherName(string name) => Answer(() => PublisherName = name);

    public Task<PublicationInfo> Publish(PublicationPublish publish) => Answer(() =>
    {
        PublishedList.Add(publish);

        return new PublicationInfo(publish.PublicationID ?? Guid.NewGuid(), publish.Kind, publish.RootID, publish.Name, PublisherName ?? "", publish.BaseVersion + 1, DateTimeOffset.UnixEpoch, true, false);
    });

    public Task<PublicationInfo> ReadPublication(Guid id) => Answer(() => InfoList.Single(x => x.ID == id));

    public Task<PublicationVersion> ReadVersion(Guid id, int number) => Answer(() => VersionList.Single(x => x.PublicationID == id && x.Number == number));

    public Task<IReadOnlyList<PublicationInfo>> ReadPublicationList(IReadOnlyList<Guid> idList) => Answer<IReadOnlyList<PublicationInfo>>(() => [.. InfoList.Where(x => idList.Contains(x.ID))]);

    public Task Unpublish(Guid id) => Answer(() =>
    {
        UnpublishedList.Add(id);
        return true;
    });

    private Task<T> Answer<T>(Func<T> answer) => IsUnreachable ? Task.FromException<T>(new RemoteException("The server could not be reached.")) : Task.FromResult(answer());
}
