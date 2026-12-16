using System.Net;
using Noxy.NET.PoE2ItemFilter.Application.Models.Publications;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class PublicationEndpointTest : IDisposable
{
    private readonly FilterApiFactory _factory = new(new() { ["Library:MaxPackageBytes"] = "2000" });

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // A package of one empty group.
    private static PublicationPublish Publish(Guid rootID, Guid? publicationID = null, int baseVersion = 0, string name = "G")
    {
        string json = $$"""{"GroupList":[{"ID":"{{rootID}}","Name":"{{name}}"}]}""";

        return new(publicationID, baseVersion, LibraryItemKindEnum.Group, rootID, name, json);
    }

    private static Task<HttpResponseMessage> Send(HttpClient client, PublicationPublish publish) => client.PostAsJsonAsync("/publications", publish, Token);

    private static async Task<PublicationInfo> Published(HttpClient client, PublicationPublish publish)
    {
        using HttpResponseMessage response = await Send(client, publish);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<PublicationInfo>(Token))!;
    }

    private static Task<HttpResponseMessage> SetName(HttpClient client, string name) => client.PutAsJsonAsync("/publisher", new { name }, Token);

    private async Task<HttpClient> Publisher(string name = "Owner")
    {
        HttpClient client = await _factory.SignUpOwner();
        using HttpResponseMessage response = await SetName(client, name);
        response.EnsureSuccessStatusCode();

        return client;
    }

    [Theory]
    [InlineData("GET", "/publisher")]
    [InlineData("PUT", "/publisher")]
    [InlineData("POST", "/publications")]
    [InlineData("GET", "/publications/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/publications/00000000-0000-0000-0000-000000000001/versions/1")]
    [InlineData("POST", "/publications/latest")]
    [InlineData("DELETE", "/publications/00000000-0000-0000-0000-000000000001")]
    public async Task Unauthenticated_Is401(string method, string path)
    {
        using HttpClient client = _factory.CreateClient();
        using HttpRequestMessage request = new(new(method), path);

        using HttpResponseMessage response = await client.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Publish_WithoutAPublisherName_Is400()
    {
        using HttpClient client = await _factory.SignUpOwner();

        using HttpResponseMessage response = await Send(client, Publish(Guid.CreateVersion7()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublisherName_IsUniqueIgnoringCase_AndHasALength()
    {
        using HttpClient owner = await Publisher("Kim");
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");

        using HttpResponseMessage taken = await SetName(other, " kIM ");
        using HttpResponseMessage empty = await SetName(other, "   ");
        using HttpResponseMessage tooLong = await SetName(other, new('n', 51));
        using HttpResponseMessage own = await SetName(owner, "KIM");

        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, own.StatusCode);
        Assert.Contains("KIM", await owner.GetStringAsync("/publisher", Token));
    }

    [Fact]
    public async Task Publish_ThenAnotherUserReadsIt_WithThePublisherNameAndNoEmail()
    {
        using HttpClient owner = await Publisher("Kim");
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");
        PublicationPublish publish = Publish(Guid.CreateVersion7());
        PublicationInfo mine = await Published(owner, publish);

        string body = await other.GetStringAsync($"/publications/{mine.ID}", Token);
        PublicationVersion version = (await other.GetFromJsonAsync<PublicationVersion>($"/publications/{mine.ID}/versions/1", Token))!;

        Assert.Contains("\"Kim\"", body);
        Assert.DoesNotContain("@", body);
        Assert.Equal((1, true), (mine.LatestVersion, mine.IsOwner));
        Assert.False((await other.GetFromJsonAsync<PublicationInfo>($"/publications/{mine.ID}", Token))!.IsOwner);
        Assert.Equal(publish.Json, version.Json);
    }

    [Fact]
    public async Task Republish_MakesTheNextVersion_AndAStaleBaseIs409()
    {
        using HttpClient client = await Publisher();
        Guid rootID = Guid.CreateVersion7();
        PublicationInfo first = await Published(client, Publish(rootID));

        PublicationInfo second = await Published(client, Publish(rootID, first.ID, 1, "G2"));
        using HttpResponseMessage stale = await Send(client, Publish(rootID, first.ID, 1, "G3"));
        using HttpResponseMessage again = await Send(client, Publish(rootID));

        Assert.Equal((2, "G2"), (second.LatestVersion, second.Name));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains("G2", (await client.GetFromJsonAsync<PublicationVersion>($"/publications/{first.ID}/versions/2", Token))!.Json);
    }

    [Fact]
    public async Task Republish_ByAnotherUser_Is404()
    {
        using HttpClient owner = await Publisher("Kim");
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");
        using HttpResponseMessage named = await SetName(other, "Sam");
        Guid rootID = Guid.CreateVersion7();
        PublicationInfo mine = await Published(owner, Publish(rootID));

        using HttpResponseMessage publish = await Send(other, Publish(rootID, mine.ID, 1));
        using HttpResponseMessage unpublish = await other.DeleteAsync($"/publications/{mine.ID}", Token);

        Assert.Equal(HttpStatusCode.NotFound, publish.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unpublish.StatusCode);
    }

    [Fact]
    public async Task Unpublish_HidesItFromOthers_NotFromTheOwner_AndRepublishBringsItBack()
    {
        using HttpClient owner = await Publisher("Kim");
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");
        Guid rootID = Guid.CreateVersion7();
        PublicationInfo mine = await Published(owner, Publish(rootID));

        using HttpResponseMessage unpublish = await owner.DeleteAsync($"/publications/{mine.ID}", Token);
        using HttpResponseMessage hidden = await other.GetAsync($"/publications/{mine.ID}", Token);
        using HttpResponseMessage hiddenVersion = await other.GetAsync($"/publications/{mine.ID}/versions/1", Token);
        bool isWithdrawn = (await owner.GetFromJsonAsync<PublicationInfo>($"/publications/{mine.ID}", Token))!.IsWithdrawn;
        PublicationInfo back = await Published(owner, Publish(rootID, mine.ID, 1));

        Assert.Equal(HttpStatusCode.NoContent, unpublish.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hiddenVersion.StatusCode);
        Assert.True(isWithdrawn);
        Assert.Equal((2, false), (back.LatestVersion, back.IsWithdrawn));
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync($"/publications/{mine.ID}/versions/1", Token)).StatusCode);
    }

    [Fact]
    public async Task Publish_Invalid_Is400_TooBig_Is413()
    {
        using HttpClient client = await Publisher();
        PublicationPublish publish = Publish(Guid.CreateVersion7());

        using HttpResponseMessage nonsense = await Send(client, publish with { Json = "nonsense" });
        using HttpResponseMessage otherRoot = await Send(client, publish with { RootID = Guid.CreateVersion7() });
        using HttpResponseMessage noName = await Send(client, publish with { Name = null! });
        using HttpResponseMessage big = await Send(client, Publish(Guid.CreateVersion7(), name: new('n', 3000)) with { Name = "Big" });

        Assert.Equal(HttpStatusCode.BadRequest, nonsense.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, otherRoot.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noName.StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, big.StatusCode);
    }

    [Fact]
    public async Task Latest_ReturnsOnlyWhatTheCallerMaySee()
    {
        using HttpClient owner = await Publisher("Kim");
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");
        PublicationInfo shown = await Published(owner, Publish(Guid.CreateVersion7()));
        PublicationInfo withdrawn = await Published(owner, Publish(Guid.CreateVersion7()));
        using HttpResponseMessage unpublish = await owner.DeleteAsync($"/publications/{withdrawn.ID}", Token);

        using HttpResponseMessage response = await other.PostAsJsonAsync("/publications/latest", new[] { shown.ID, withdrawn.ID, Guid.NewGuid() }, Token);
        using HttpResponseMessage tooMany = await other.PostAsJsonAsync("/publications/latest", Enumerable.Range(0, 501).Select(_ => Guid.NewGuid()), Token);

        Assert.Equal([shown.ID], (await response.Content.ReadFromJsonAsync<List<PublicationInfo>>(Token))!.Select(x => x.ID));
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
    }
}
