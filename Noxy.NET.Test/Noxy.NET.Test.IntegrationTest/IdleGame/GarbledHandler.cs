using System.Net;
using System.Text;

namespace Noxy.NET.Test.IdleGame;

// Answers one path with a page where an answer should be, as a proxy can.
public sealed class GarbledHandler(string path) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return request.RequestUri?.AbsolutePath == path
            ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html></html>", Encoding.UTF8, "text/html") })
            : base.SendAsync(request, cancellationToken);
    }
}
