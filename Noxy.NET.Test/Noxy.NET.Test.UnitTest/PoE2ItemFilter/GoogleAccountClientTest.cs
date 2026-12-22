using System.Buffers.Text;
using System.Net;
using System.Text;
using Noxy.NET.PoE2ItemFilter.Storage;
using Noxy.NET.Shared.Interfaces;
using Noxy.NET.Test.PoE2ItemFilter.Fakes;

namespace Noxy.NET.Test.PoE2ItemFilter;

public class GoogleAccountClientTest
{
    private readonly FakeAccountStorage _storage = new();

    [Fact]
    public async Task SignInWithGoogle_SavesTheEmailOfTheToken()
    {
        string payload = Base64Url.EncodeToString(Encoding.UTF8.GetBytes("""{"email":"me@example.com"}"""));
        Server server = new();
        ServerAccountClient account = new(new(server), _storage, new Google($"header.{payload}.signature"));

        Assert.True(await account.SignInWithGoogle("http://server/", null));

        Assert.Equal("http://server/Auth/Google", server.Asked);
        Assert.Equal("me@example.com", _storage.Data?.Email);
    }

    private sealed class Google(string? token) : IGoogleSignInService
    {
        public Task<string?> GetIdToken(CancellationToken cancellationToken) => Task.FromResult(token);
    }

    private sealed class Server : HttpMessageHandler
    {
        public string? Asked { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked = request.RequestUri?.ToString();

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"accessToken":"a","refreshToken":"r"}""", Encoding.UTF8, "application/json") });
        }
    }
}
