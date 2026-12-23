namespace Noxy.NET.Test.IdleGame;

// The requests to one path never arrive.
public sealed class FailingHandler(string path) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return request.RequestUri?.AbsolutePath == path ? throw new HttpRequestException("Down.") : base.SendAsync(request, cancellationToken);
    }
}
