using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.MediaPlayer.Api;

public class AuthRouteTest : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose()
    {
        _factory.Dispose();
    }

    [Fact]
    public void AuthRoutes_AreTheOnesTheAppCalls()
    {
        IEnumerable<string> routes = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Select(x => x.RoutePattern.RawText!)
            .Where(x => x.StartsWith("Auth/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

        Assert.Equal(["Auth/Google", "Auth/Refresh", "Auth/RegistrationMode", "Auth/SignIn", "Auth/SignUp", "Auth/Status"], routes);
    }
}
