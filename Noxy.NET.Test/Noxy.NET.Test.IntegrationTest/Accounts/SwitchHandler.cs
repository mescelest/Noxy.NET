namespace Noxy.NET.Test.Accounts;

// The way to the login server, which a test can cut.
public sealed class SwitchHandler(Func<bool> isCut) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return isCut() ? throw new HttpRequestException("The login server is away.") : base.SendAsync(request, cancellationToken);
    }
}
