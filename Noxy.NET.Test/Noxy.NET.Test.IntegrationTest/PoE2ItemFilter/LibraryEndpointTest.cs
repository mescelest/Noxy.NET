using System.Net;
using System.Text;
using Noxy.NET.PoE2ItemFilter.Application.Models.Sync;
using Noxy.NET.PoE2ItemFilter.Domain.Enums;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class LibraryEndpointTest : IDisposable
{
    private readonly FilterApiFactory _factory = new(new() { ["Library:MaxItemsPerPush"] = "3", ["Library:MaxItemBytes"] = "2000" });

    public void Dispose()
    {
        _factory.Dispose();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static LibraryItem Group(Guid id, string name = "G") => new(LibraryItemKindEnum.Group, id, $$"""{"ID":"{{id}}","Name":"{{name}}"}""", false);

    private static Task<HttpResponseMessage> Push(HttpClient client, long baseRevision, params LibraryItem[] changeList)
    {
        return client.PutAsJsonAsync("/library", new LibraryPush(baseRevision, changeList), Token);
    }

    private static async Task<LibrarySnapshot> Read(HttpClient client, string path = "/library")
    {
        return (await client.GetFromJsonAsync<LibrarySnapshot>(path, Token))!;
    }

    [Theory]
    [InlineData("GET", "/library")]
    [InlineData("GET", "/library/changes?since=0")]
    [InlineData("PUT", "/library")]
    [InlineData("GET", "/publisher")]
    [InlineData("GET", "/publications")]
    public async Task Unauthenticated_Is401(string method, string path)
    {
        using HttpClient client = _factory.CreateClient();
        using HttpRequestMessage request = new(new(method), path);

        using HttpResponseMessage response = await client.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Push_ThenRead_RoundTrips()
    {
        using HttpClient client = await _factory.SignUp();
        LibraryItem first = Group(Guid.CreateVersion7()), second = Group(Guid.CreateVersion7());

        using HttpResponseMessage response = await Push(client, 0, first);
        await Push(client, 1, second);

        Assert.Equal(new(true, 1), await response.Content.ReadFromJsonAsync<PushResult>(Token));
        Assert.Equal(new[] { first, second }.OrderBy(x => x.ItemID), (await Read(client)).ItemList.OrderBy(x => x.ItemID));
        Assert.Equal([second], (await Read(client, "/library/changes?since=1")).ItemList);
    }

    [Fact]
    public async Task Push_Stale_Is409_AndWritesNothing()
    {
        using HttpClient client = await _factory.SignUp();
        LibraryItem item = Group(Guid.CreateVersion7());
        await Push(client, 0, item);

        using HttpResponseMessage response = await Push(client, 0, Group(Guid.CreateVersion7()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(new(false, 1), await response.Content.ReadFromJsonAsync<PushResult>(Token));
        Assert.Equal([item], (await Read(client)).ItemList);
    }

    [Fact]
    public async Task OneUser_NeverSeesAnothers()
    {
        using HttpClient owner = await _factory.SignUp();
        using HttpClient other = await _factory.SignUp("other@example.com");
        Guid id = Guid.CreateVersion7();
        await Push(owner, 0, Group(id, "mine"));

        Assert.Empty((await Read(other)).ItemList);
        Assert.Empty((await Read(other, "/library/changes?since=0")).ItemList);

        await Push(other, 0, Group(id, "theirs"));

        Assert.Equal([Group(id, "mine")], (await Read(owner)).ItemList);
    }

    [Fact]
    public async Task Push_AnInvalidItem_Is400_AndWritesNothing()
    {
        using HttpClient client = await _factory.SignUp();

        using HttpResponseMessage response = await Push(client, 0, Group(Guid.CreateVersion7()), new(LibraryItemKindEnum.Block, Guid.CreateVersion7(), "nonsense", false));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await Read(client)).ItemList);
    }

    [Fact]
    public async Task Push_TooManyItems_OrTooBigAnItem_Is413()
    {
        using HttpClient client = await _factory.SignUp();

        using HttpResponseMessage many = await Push(client, 0, [.. Enumerable.Range(0, 4).Select(_ => Group(Guid.CreateVersion7()))]);
        using HttpResponseMessage big = await Push(client, 0, Group(Guid.CreateVersion7(), new('n', 3000)));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, many.StatusCode);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, big.StatusCode);
    }

    [Theory]
    [InlineData("""{"baseRevision":0}""")]
    [InlineData("""{"baseRevision":0,"changeList":[null]}""")]
    public async Task Push_WithoutItems_Is400(string body)
    {
        using HttpClient client = await _factory.SignUp();

        using HttpResponseMessage response = await client.PutAsync("/library", new StringContent(body, Encoding.UTF8, "application/json"), Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AccountData_DeletesThatPersonsLibrary_AndNobodyElses()
    {
        using HttpClient owner = await _factory.SignUp();
        using HttpClient other = await _factory.SignUp("other@example.com");
        await Push(owner, 0, Group(Guid.CreateVersion7()));
        await Push(other, 0, Group(Guid.CreateVersion7()));
        using HttpRequestMessage request = new(HttpMethod.Delete, $"/AccountData/{await _factory.UserID("other@example.com")}");
        request.Headers.Add("X-App-Secret", FilterApiFactory.Secret);

        using HttpResponseMessage response = await _factory.CreateClient().SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await Read(other)).ItemList);
        Assert.Single((await Read(owner)).ItemList);
    }
}
