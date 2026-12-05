using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Noxy.NET.MediaPlayer.API.Configurations;
using Noxy.NET.MediaPlayer.Domain.Responses.Authentication;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Api;

// The status answer is how the app tells a Noxy MediaPlayer server from any other web server, and it is asked on every typed address.
public class ServerStatusTest : IDisposable
{
    private const int PermitLimit = 3;

    private readonly ApiFactory _factory = new(new() { [ConfigurationPath.Combine(ConfigRateLimitAuth.SectionName, nameof(ConfigRateLimitAuth.PermitLimit))] = PermitLimit.ToString() });
    private readonly HttpClient _client;

    public ServerStatusTest()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetStatus_Anonymous_ReturnsIdentity()
    {
        using HttpResponseMessage response = await _client.GetAsync("/Auth/Status", Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        ResponseServerStatus? status = await response.Content.ReadFromJsonAsync<ResponseServerStatus>(Token);
        Assert.Equal("Noxy.NET.MediaPlayer", status?.Name);
    }

    [Fact]
    public async Task GetStatus_ManyRequests_AreNotRateLimited()
    {
        for (int index = 0; index < PermitLimit * 5; index++)
        {
            using HttpResponseMessage response = await _client.GetAsync("/Auth/Status", Token);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
