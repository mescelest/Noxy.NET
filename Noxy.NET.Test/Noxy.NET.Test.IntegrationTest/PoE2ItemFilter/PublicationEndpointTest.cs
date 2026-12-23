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
    [InlineData("GET", "/publications")]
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

    private static async Task<PublicationSearchResult> Search(HttpClient client, string query = "") => (await client.GetFromJsonAsync<PublicationSearchResult>($"/publications?{query}", Token))!;

    [Fact]
    public async Task Search_All_FindsOthersByPartOfTheName_WhateverTheCase()
    {
        using HttpClient owner = await Publisher("Kim");
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");
        PublicationInfo mine = await Published(owner, Publish(Guid.CreateVersion7(), name: "Ærlig Rares"));
        await Published(owner, Publish(Guid.CreateVersion7(), name: "Currency"));

        PublicationInfo found = Assert.Single((await Search(other, $"text={Uri.EscapeDataString("  ærlig ")}")).List);

        Assert.Equal((mine.ID, "Kim", false), (found.ID, found.PublisherName, found.IsOwner));
    }

    [Fact]
    public async Task Search_NewestFirst()
    {
        using HttpClient owner = await Publisher();
        Guid rootID = Guid.CreateVersion7();
        PublicationInfo first = await Published(owner, Publish(rootID, name: "A"));
        PublicationInfo second = await Published(owner, Publish(Guid.CreateVersion7(), name: "B"));
        List<Guid> before = [.. (await Search(owner)).List.Select(x => x.ID)];

        await Published(owner, Publish(rootID, first.ID, 1, "A"));

        Assert.Equal([second.ID, first.ID], before);
        Assert.Equal([first.ID, second.ID], (await Search(owner)).List.Select(x => x.ID));
    }

    [Fact]
    public async Task Search_Kind_KeepsOnlyThatKind()
    {
        using HttpClient owner = await Publisher();
        PublicationInfo group = await Published(owner, Publish(Guid.CreateVersion7()));

        Assert.Equal([group.ID], (await Search(owner, "kind=Group")).List.Select(x => x.ID));
        Assert.Empty((await Search(owner, "kind=Block")).List);
    }

    [Fact]
    public async Task Search_Unpublished_IsInMineOnly()
    {
        using HttpClient owner = await Publisher("Kim");
        using HttpClient other = await _factory.SignUpInvited(owner, "other@example.com");
        PublicationInfo mine = await Published(owner, Publish(Guid.CreateVersion7()));
        using HttpResponseMessage unpublish = await owner.DeleteAsync($"/publications/{mine.ID}", Token);

        Assert.Empty((await Search(owner)).List);
        Assert.Empty((await Search(other)).List);
        Assert.Empty((await Search(other, "mine=true")).List);
        Assert.True(Assert.Single((await Search(owner, "mine=true")).List).IsWithdrawn);
    }

    [Fact]
    public async Task Search_Pages()
    {
        using HttpClient owner = await Publisher();
        for (int i = 0; i < 51; i++) await Published(owner, Publish(Guid.CreateVersion7(), name: $"G{i}"));

        PublicationSearchResult first = await Search(owner);
        PublicationSearchResult second = await Search(owner, "page=1");

        Assert.Equal((50, true), (first.List.Count, first.HasMore));
        Assert.Equal((1, false), (second.List.Count, second.HasMore));
    }

    [Theory]
    [InlineData("page=-1")]
    [InlineData("kind=Link")]
    [InlineData("kind=99")]
    [InlineData("text=TOOLONG")]
    public async Task Search_BadRequest_Is400(string query)
    {
        using HttpClient owner = await Publisher();

        using HttpResponseMessage response = await owner.GetAsync($"/publications?{query.Replace("TOOLONG", new string('n', 257))}", Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
