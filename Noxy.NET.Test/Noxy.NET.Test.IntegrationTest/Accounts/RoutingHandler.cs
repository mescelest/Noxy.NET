namespace Noxy.NET.Test.Accounts;

// A service and its login server are both "localhost" in the tests: what starts with /apps/ is the login server's.
public sealed class RoutingHandler(HttpMessageHandler service, HttpMessageHandler accounts) : HttpMessageHandler
{
    private readonly HttpMessageInvoker _service = new(service);
    private readonly HttpMessageInvoker _accounts = new(accounts);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        bool isAccounts = request.RequestUri!.AbsolutePath.StartsWith("/apps/", StringComparison.Ordinal);

        return (isAccounts ? _accounts : _service).SendAsync(request, cancellationToken);
    }
}
