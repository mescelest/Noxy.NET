using System.Net;

namespace Noxy.NET.Test.Accounts;

// Stands in for the services: notes what the login server asks of them.
public sealed class FakeAppServer : HttpMessageHandler
{
    public HttpStatusCode Answer { get; set; } = HttpStatusCode.NoContent;

    /// <summary>The hosts that answer with a failure, whatever <see cref="Answer" /> says.</summary>
    public HashSet<string> FailingHostList { get; } = [];

    public List<(HttpMethod Method, Uri Address, string? Secret)> RequestList { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestList.Add((request.Method, request.RequestUri!, request.Headers.TryGetValues("X-App-Secret", out IEnumerable<string>? values) ? values.Single() : null));

        return Task.FromResult(new HttpResponseMessage(FailingHostList.Contains(request.RequestUri!.Host) ? HttpStatusCode.InternalServerError : Answer));
    }
}
