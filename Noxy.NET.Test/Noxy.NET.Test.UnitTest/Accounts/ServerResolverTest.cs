using System.Net;
using System.Net.Http.Json;
using Noxy.NET.Accounts.Presentation.Services;

namespace Noxy.NET.Test.Accounts;

public class ServerResolverTest
{
    private const string Login = "Noxy.NET.Accounts";

    // Answers Auth/Status at the given addresses, and 404 everywhere else.
    private sealed class StatusHandler(Dictionary<string, ResponseServerStatus> answers) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(answers.TryGetValue(request.RequestUri!.ToString(), out ResponseServerStatus? status)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(status) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private static Task<string?> Resolve(string typed, string at, ResponseServerStatus status)
    {
        ServerResolver resolver = new(new(new StatusHandler(new() { [at] = status })));

        return resolver.Resolve(typed, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task AService_SaysWhereItsAccountsAre()
    {
        string? address = await Resolve("music.example.com", "https://music.example.com/Auth/Status", new() { Name = "Noxy.NET.MediaPlayer", AccountsAddress = "https://accounts.example.com/apps/mediaplayer" });

        Assert.Equal("https://accounts.example.com/apps/mediaplayer", address);
    }

    [Fact]
    public async Task AService_OverHttps_CannotSendThePasswordOnOverHttp()
    {
        string? address = await Resolve("music.example.com", "https://music.example.com/Auth/Status", new() { Name = "Noxy.NET.MediaPlayer", AccountsAddress = "http://accounts.example.com/apps/mediaplayer" });

        Assert.Null(address);
    }

    [Theory]
    [InlineData("https://accounts.example.com/apps/mediaplayer", "https://accounts.example.com/apps/mediaplayer/Auth/Status", "https://accounts.example.com/apps/mediaplayer")]
    [InlineData("accounts.example.com", "https://accounts.example.com/apps/accounts/Auth/Status", "https://accounts.example.com/apps/accounts")]
    [InlineData("localhost:5194", "http://localhost:5194/apps/accounts/Auth/Status", "http://localhost:5194/apps/accounts")]
    public async Task TheLoginServer_IsFoundByWhatIsTyped(string typed, string at, string expected)
    {
        Assert.Equal(expected, await Resolve(typed, at, new() { Name = Login }));
    }

    [Theory]
    [InlineData("example.com")]
    [InlineData("not an address")]
    public async Task AnythingElse_IsNothing(string typed)
    {
        Assert.Null(await Resolve(typed, "https://example.com/Auth/Status", new() { Name = "Something else" }));
    }
}
